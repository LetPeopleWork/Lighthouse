// Does what a person does with metrics reports in a real browser, step by step, and prints what the page then shows.
// Started by metrics-reports-show.py with the scenario "steps", whose details are
// people: each person's name and API key; steps: [what to do, its details], where "who" names the person, Alex if none.
// A step that finds nothing to look at stops the whole run with an error.
import { execFileSync } from "node:child_process";
import { mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { DatabaseSync } from "node:sqlite";
import {
	address, buttons, details, dialog, goTo, next, oneLine, open, openWizard, pageText, reportShown, run, say, settle,
} from "./report-screen.mjs";
import {
	focusOf, linesOf, pickReports, pressInTheMessage, readThenAndNow, tabTo, waitForTheExport,
} from "./report-steps.mjs";
import { moreVerbs } from "./metrics-reports-half.mjs";

const pages = new Map();
const answers = new Map();
/** Which of a person's questions are disturbed, and how: "fails" or "is held back". */
const faults = new Map();
const heldBack = [];

const pageOf = async (who) => {
	if (pages.has(who)) return pages.get(who);
	const page = await open(details.people[who]);
	pages.set(who, page);
	page.on("response", async (answer) => {
		const sent = answer.request().postData() ?? "";
		const change = sent.match(/mutation (\w+)/)?.[1];
		if (!change) return;
		const { variables } = JSON.parse(sent);
		const payload = answer.json().then(({ data, errors }) => {
			const came = data && Object.values(data)[0];
			if (!came) return `error ${JSON.stringify(errors)}`;
			return `refusal ${JSON.stringify(came.refusal)}${came.report ? `, report ${came.report.id}` : ""}`;
		});
		answers.set(who, [
			`    the page sent ${change} with ${JSON.stringify(variables)}`,
			`    it received status ${answer.status()}, ${await payload}`,
		]);
	});
	await page.route("**/api/graphql", async (route) => {
		const { query } = JSON.parse(route.request().postData());
		const how = (faults.get(who) ?? []).find((one) => new RegExp(`query ${one.query}\\b`).test(query))?.how;
		if (how === "fails") return route.fulfill({ status: 500 });
		if (how === "is held back") {
			heldBack.push(() => route.continue().catch(() => {}));
			return undefined;
		}
		return route.fallback();
	});
	return page;
};

const sayAnswer = async (page, who) => {
	await page.waitForTimeout(200);
	for (const line of answers.get(who) ?? ["    the page sent no change to the server"]) say(line);
	answers.delete(who);
};

const mustFind = (found, what) => {
	if (!found || found.length === 0) throw new Error(`NOTHING FOUND: ${what}`);
	return found;
};

const quoted = (names) => names.map((name) => `"${name}"`).join(", ");

// ----------------------------------------------------------------------------------------------------------- the wizard

const lastButton = async (page) => {
	const button = dialog(page).last().getByRole("button", { name: /^(Next|Create|Create \d+ reports|Save)$/ }).last();
	if (!(await button.count())) return "there is no button to go on or to save";
	return `"${await button.innerText()}" ${(await button.isDisabled()) ? "is greyed out and cannot be pressed" : "can be pressed"}`;
};

const readStep = (page) =>
	dialog(page).last().evaluate((element) => {
		const boxOf = (input) =>
			`[${input.checked ? "x" : " "}] ${input.closest("label").innerText.trim()}${input.disabled ? " (greyed out)" : ""}`;
		const rowOf = (remove) => remove.parentElement.parentElement;
		const removes = [...element.querySelectorAll('button[aria-label^="Remove "]')];
		const rows = removes.map((remove) => {
			const row = rowOf(remove);
			const [up, down] = ["up", "down"].map((way) => row.querySelector(`button[aria-label^="Move "][aria-label$=" ${way}"]`));
			return {
				name: row.firstElementChild.innerText.trim(),
				boxes: [...row.querySelectorAll('input[type="checkbox"]')].map(boxOf),
				says: [...row.querySelectorAll("p.Mui-error")].map((line) => line.innerText.trim()),
				up: !up.disabled,
				down: !down.disabled,
			};
		});
		return {
			rows,
			boxes: [...element.querySelectorAll('input[type="checkbox"]')]
				.filter((input) => !removes.some((remove) => rowOf(remove).contains(input)))
				.map(boxOf),
			empty: element.innerText.includes("No sections yet"),
			// The boxes about notes stand above the field for the name when that field follows them on the page.
			notesFirst: (() => {
				const labels = [...element.querySelectorAll("label")];
				const notes = labels.find((label) => /Include notes in the PDF/.test(label.innerText));
				const name = element.querySelector('input[type="text"]');
				return notes && name ? Boolean(notes.compareDocumentPosition(name) & Node.DOCUMENT_POSITION_FOLLOWING) : null;
			})(),
			spoken: [...element.querySelectorAll('[role="status"]')].map((line) => line.textContent).join(" "),
			alerts: [...element.querySelectorAll('[role="alert"]')].map((alert) => alert.innerText.trim()),
			name: element.querySelector('input[type="text"]')?.value,
		};
	});

const sayOrder = async (page) => {
	await page.waitForTimeout(250);
	const { rows, spoken } = await readStep(page);
	say(`      order now: ${rows.map(({ name }) => name).join(", ") || "(no section)"}`);
	say(`      the keyboard is on ${await focusOf(page)}; the text for screen readers is "${spoken}"`);
};

const readPicker = (page) =>
	dialog(page).last().evaluate((element) => ({
		title: element.querySelector("h2")?.innerText.trim(),
		note: [...element.querySelectorAll("p")].map((line) => line.innerText.trim()).filter((line) => line.startsWith("No section")),
		groups: [...element.querySelectorAll("ul")].map((list) => ({
			heading: list.querySelector(".MuiListSubheader-root")?.innerText.trim(),
			entries: [...list.querySelectorAll(".MuiListItem-root")].map((item) => ({
				name: item.querySelector(".MuiListItemText-root").innerText.trim(),
				beside: [...item.querySelectorAll(":scope > p")].map((line) => line.innerText.trim()),
				add: item.querySelector("button")?.innerText.trim(),
			})),
		})),
	}));

/** The names the picker offers with a button, as they end: "Completed" stands for "Work Items Completed". */
const buttonToAdd = async (page, name) => {
	const labels = await dialog(page).last().locator('button[aria-label^="Add "]').evaluateAll((all) => all.map((one) => one.getAttribute("aria-label")));
	const label = labels.find((one) => one === `Add ${name}`) ?? labels.find((one) => one.endsWith(name));
	mustFind(label, `the picker has no button to add "${name}"; it has ${labels.join(", ")}`);
	return label;
};

// ----------------------------------------------------------------------------------- the charts of a report and the tab

/** Reads one chart wherever it stands: its texts, and how many shapes of each kind are drawn. */
const readChart = (body) => {
	const own = body.querySelector(".MuiTypography-h6");
	const walker = document.createTreeWalker(body, NodeFilter.SHOW_TEXT);
	const texts = [];
	while (walker.nextNode()) {
		const holder = walker.currentNode.parentElement;
		const text = walker.currentNode.textContent.replaceAll("\u200b", "").replaceAll(/\s+/g, " ").trim();
		if (!text || holder.closest("style, title, script") || own?.contains(holder) || !holder.checkVisibility({ visibilityProperty: true })) continue;
		texts.push(text);
	}
	const shapes = {};
	for (const shape of body.querySelectorAll("svg path, svg rect, svg circle, svg line")) {
		if (shape.closest(".MuiSvgIcon-root") || !shape.checkVisibility()) continue;
		const kind = shape.tagName.toLowerCase();
		shapes[kind] = (shapes[kind] ?? 0) + 1;
	}
	const spinner = [...(body.parentElement?.children ?? [])].some((one) => one.matches('[role="progressbar"]'));
	return {
		key: body.dataset.testid.replace("widget-shell-body-", ""),
		ownTitle: own?.innerText?.trim() || own?.textContent.trim(),
		texts,
		shapes,
		spinner,
		opacity: getComputedStyle(body).opacity,
		retry: [...body.querySelectorAll("button")].some((button) => button.innerText.trim() === "Retry"),
	};
};

const REPORT = '[data-testid="widget-shell-body-report"]';
const SECTIONS = `${REPORT} [data-testid^="widget-shell-body-"]`;

const readSections = async (page) => {
	const found = [];
	for (const body of await page.locator(SECTIONS).all()) {
		const chart = await body.evaluate(readChart);
		const frame = await body.evaluate((element) => {
			const paper = element.closest(".MuiPaper-root");
			const all = paper.closest('[data-testid="widget-shell-body-report"]').getBoundingClientRect();
			return {
				title: paper.querySelector("h6").innerText.trim(),
				width: Math.round((paper.getBoundingClientRect().width / all.width) * 100),
				header: paper.firstElementChild.innerText.trim().split("\n").slice(1).join(" "),
			};
		});
		found.push({ ...chart, ...frame });
	}
	return found;
};

const waitForCharts = async (page) => {
	const start = Date.now();
	let still = 1;
	while (still && Date.now() - start < 40000) {
		// A chart asks for its data once the reader comes near it, so every one is scrolled to.
		for (const body of await page.locator(SECTIONS).all()) await body.scrollIntoViewIfNeeded().catch(() => {});
		await page.waitForTimeout(400);
		still = await page.locator(`${REPORT} [role="progressbar"]`).count();
	}
	await settle(page);
	if (still) say(`      after 40 s ${still} spinner(s) are still on the page`);
	return page.evaluate(() => window.scrollTo(0, 0));
};

const shapesOf = (shapes) => Object.entries(shapes).map(([kind, count]) => `${count} ${kind}`).join(", ") || "no shape";
const some = (texts, most = 40) => `${texts.slice(0, most).join(" | ")}${texts.length > most ? ` ... and ${texts.length - most} more` : ""}`;

const saySection = ({ title, width, header, texts, shapes, spinner, opacity, retry }, at) => {
	const look = spinner ? (texts.length ? `a spinner over what was there, dimmed to ${opacity}` : "a spinner and no chart") : retry ? "a message with the button Retry" : "drawn";
	say(`      ${at + 1}. "${title}" (${width}% of the report's width): ${look}; ${shapesOf(shapes)}${header ? `; beside the title: ${header}` : ""}`);
	if (texts.length) say(`           texts: ${some(texts)}`);
};

const headerOf = (page) =>
	page.locator(REPORT).evaluate((element) => {
		const first = element.querySelector(".MuiStack-root")?.firstElementChild;
		return first && !first.querySelector("h6") ? first.innerText.trim() : "";
	});

/** The large charts of the Metrics tab as it was last read, by the key both the tab and the report put on a chart. */
let tab = new Map();
let offeredByPicker = [];

const differing = (first, second) => {
	const rest = [...second];
	return first.filter((text) => {
		const at = rest.indexOf(text);
		if (at >= 0) rest.splice(at, 1);
		return at < 0;
	});
};

// ------------------------------------------------------------------------------------------------------------- the PDF

let printPageText = "";
const mm = (points) => Math.round((points / 72) * 25.4);

/** One page of the PDF as a picture: its ground, and between which edges anything is drawn below the line at the top. */
const lookAt = (file, top, bottom) => {
	const bytes = readFileSync(file);
	const [head, width, height] = bytes.subarray(0, 30).toString("latin1").match(/^P6\s+(\d+)\s+(\d+)\s+\d+\s/);
	const [across, down] = [Number(width), Number(height)];
	const at = (x, y) => head.length + (y * across + x) * 3;
	const isInk = (x, y) => [0, 1, 2].some((part) => bytes[at(x, y) + part] < 245);
	let dark = 0;
	const edges = { left: across, right: 0, top: down, bottom: 0 };
	for (let y = 0; y < down; y++) {
		for (let x = 0; x < across; x++) {
			if (bytes[at(x, y)] + bytes[at(x, y) + 1] + bytes[at(x, y) + 2] < 300) dark++;
			if (y < top * 2 || y > bottom * 2 || !isInk(x, y)) continue;
			edges.left = Math.min(edges.left, x);
			edges.right = Math.max(edges.right, x);
			edges.top = Math.min(edges.top, y);
			edges.bottom = Math.max(edges.bottom, y);
		}
	}
	const corner = [0, 1, 2].map((part) => bytes[at(2, 2) + part].toString(16).padStart(2, "0")).join("");
	// Two dots are one millimetre at the resolution asked for.
	return { corner, dark: ((dark / (across * down)) * 100).toFixed(1), edges: Object.fromEntries(Object.entries(edges).map(([side, dots]) => [side, Math.round(dots / 2)])) };
};

const DOTS_PER_INCH = "50.8";

const readPdf = async (page, options) => {
	const folder = mkdtempSync(join(tmpdir(), "metrics-reports-pdf."));
	try {
		const file = join(folder, "report.pdf");
		await page.pdf({ path: file, format: "A4", preferCSSPageSize: true, printBackground: true, ...options });
		const ask = (program, ...more) => execFileSync(program, more, { encoding: "utf8" });
		const texts = ask("pdftotext", "-layout", file, "-").split("\f").slice(0, -1);
		const sizes = [...ask("pdfinfo", "-f", "1", "-l", "999", file).matchAll(/Page\s+\d+ size:\s+([\d.]+) x ([\d.]+)/g)].map(([, wide, high]) => [mm(Number(wide)), mm(Number(high))]);
		ask("pdftoppm", "-r", DOTS_PER_INCH, file, join(folder, "sheet"));
		const pictures = readdirSync(folder).filter((name) => name.endsWith(".ppm")).sort();
		const words = ask("pdftotext", "-bbox", file, "-").split("<page ").slice(1).map((sheet) =>
			[...sheet.matchAll(/yMin="([\d.]+)" xMax="[\d.]+" yMax="([\d.]+)">([^<]*)</g)].map(([, from, to, word]) => ({ from: mm(Number(from)), to: mm(Number(to)), word })));
		return texts.map((text, at) => {
			const credit = words[at].findLast(({ word }) => word === "Made")?.from ?? sizes[at][1];
			const line = words[at].find(({ word }) => word === "Produced")?.to ?? 0;
			return {
				size: sizes[at],
				lines: text.split("\n").map((one) => one.trim().replace(/ {4,}/g, "    ")).filter(Boolean),
				picture: lookAt(join(folder, pictures[at]), line + 3, credit - 8),
				credit,
			};
		});
	} finally {
		rmSync(folder, { recursive: true, force: true });
	}
};

/** The charts on the print page in their order: the height of each drawing and the texts in it. */
const printedCharts = (page) =>
	page.evaluate(() => {
		// The name of a chart is the first thing in the box that is never split between two pages; other texts can have its look.
		const neverSplit = (element) => element !== null && (getComputedStyle(element).breakInside === "avoid" || neverSplit(element.parentElement));
		const boxes = [...document.querySelectorAll(".MuiTypography-h6")]
			.map((title) => ({ title, box: title.parentElement }))
			.filter(({ title, box }) => box.firstElementChild === title && neverSplit(box));
		return boxes.filter(({ box }) => !boxes.some((other) => other.box !== box && other.box.contains(box))).map(({ title, box: whole }) => {
			const drawings = [...whole.querySelectorAll("svg")].filter((svg) => !svg.closest(".MuiSvgIcon-root") && svg.getBoundingClientRect().height > 100);
			const largest = drawings.sort((one, other) => other.getBoundingClientRect().height - one.getBoundingClientRect().height)[0];
			const box = largest?.getBoundingClientRect();
			return {
				name: title.innerText.trim(),
				high: box && Math.round((box.height / 96) * 25.4),
				wide: box && Math.round((box.width / 96) * 25.4),
				texts: largest ? [...largest.querySelectorAll("text")].map((text) => text.textContent.trim()).filter(Boolean) : [],
			};
		});
	});

const withoutSpaces = (text) => text.replaceAll(/\s/g, "");

/** A list beside a chart puts its column names on the line of the chart's name. */
const beforeItsList = (line) => line.split("    ")[0];

const sayCharts = (charts, sheets) => {
	say(`      ${charts.length} chart(s) on ${sheets.length} page(s):`);
	for (const { name, high, wide, texts } of charts) {
		const on = sheets.flatMap(({ lines }, at) => (lines.some((line) => withoutSpaces(beforeItsList(line)) === withoutSpaces(name)) ? [at] : []));
		if (!high) {
			say(`        "${name}": its name stands on page ${on.map((at) => at + 1).join(", ") || "(none)"}; it has no drawing, only text`);
			continue;
		}
		const sheet = sheets[on[0]];
		const held = sheet ? withoutSpaces(sheet.lines.join("")) : "";
		const missing = texts.filter((text) => !held.includes(withoutSpaces(text)));
		say(`        "${name}": its name stands on page ${on.map((at) => at + 1).join(", ") || "(none)"}; the drawing is ${high} mm high and ${wide} mm wide, the page ${sheet?.size[1]} mm high and ${sheet?.size[0]} mm wide; of the ${texts.length} texts in the drawing ${texts.length - missing.length} are found on that page${missing.length ? `, not found: ${some([...new Set(missing)], 12)}` : ""}`);
	}
};

// ------------------------------------------------------------------------------------------------- changing the unit's data

const database = (readOnly) => new DatabaseSync(process.env.EXAMINE_DATABASE, { readOnly, timeout: 20000 });
const oneRow = (statement, ...values) => {
	const held = database(true);
	try {
		return held.prepare(statement).get(...values);
	} finally {
		held.close();
	}
};

const sayPage = async (page) => {
	say(`    the page shows: ${await pageText(page)}`);
	say(`    its buttons: ${quoted(await buttons(page, page.locator("main").first()))}`);
};

const VERBS = {
	"open the page": async (page, { path }) => {
		await goTo(page, path);
		await sayPage(page);
	},

	"read the page": async (page) => {
		say(`    the address is now ${new URL(page.url()).pathname}`);
		await sayPage(page);
	},

	"open the report": async (page, { path }) => {
		await goTo(page, path);
		await reportShown(page);
	},

	"load the page again": async (page) => {
		await page.reload();
		await reportShown(page);
	},

	"read the message of the page": async (page) => say(`    the page shows: ${await pageText(page)}`),

	"open the wizard": async (page, { path }) => {
		await goTo(page, path);
		await openWizard(page, path === "/reports" ? "Create reports" : "Create Report");
	},

	"read the types": async (page) => {
		const types = await dialog(page).last().evaluate((element) =>
			[...element.querySelectorAll('input[type="radio"]')].map((one) => ({
				text: one.closest("label").innerText.trim().replace(/\s*\n\s*/g, " / "),
				chosen: one.checked,
				greyed: one.disabled,
			})));
		mustFind(types, "the step Type offers no type");
		for (const { text, chosen, greyed } of types) say(`      (${chosen ? "o" : " "}) ${text}${greyed ? " (greyed out)" : ""}`);
		say(`      ${await lastButton(page)}`);
	},

	"choose the type": async (page, { title }) => {
		say(`    chooses the type "${title}"`);
		await dialog(page).getByRole("radio", { name: new RegExp(`^${title}`) }).click();
	},

	"next": async (page) => {
		say('    presses "Next"');
		await next(page).click();
		await page.waitForTimeout(300);
	},

	"back": async (page) => {
		say('    presses "Back"');
		await dialog(page).getByRole("button", { name: "Back", exact: true }).click();
		await page.waitForTimeout(300);
	},

	"read the dialog": async (page) => {
		const values = await dialog(page).last().locator("input:not([type=checkbox]):not([type=radio])").evaluateAll((all) => all.map((one) => `${one.getAttribute("aria-label") ?? one.closest("div.MuiFormControl-root")?.querySelector("label")?.innerText ?? "field"} = "${one.value}"`));
		say(`      the dialog shows: ${oneLine(await dialog(page).last().innerText())}`);
		if (values.length) say(`      its fields: ${values.join("; ")}`);
		say(`      ${await lastButton(page)}`);
	},

	"type the days": async (page, { days }) => {
		const field = dialog(page).getByLabel("Time range in days back");
		await field.fill(String(days));
		const refusal = await dialog(page).locator('[role="alert"]').allInnerTexts();
		say(`      ${days} typed: ${refusal.length ? `the step says "${refusal.join(" / ")}"` : "the step says nothing"}; ${await lastButton(page)}`);
	},

	"read the sections": async (page) => {
		const { rows, boxes, empty, notesFirst, alerts, name } = await readStep(page);
		rows.forEach(({ name: called, boxes: inside, says, up, down }, at) => {
			const greyed = [...(up ? [] : ["up"]), ...(down ? [] : ["down"])];
			say(`      ${at + 1}. ${called}${inside.length ? `   ${inside.join("  ")}` : ""}${greyed.length ? `   (greyed out: ${greyed.join(", ")})` : ""}${says.length ? `   says: ${says.join(" / ")}` : ""}`);
		});
		if (empty) say('      the step says "No sections yet"');
		if (!rows.length && !empty) throw new Error("NOTHING FOUND: the step has no section and does not say so");
		say(`      below the sections: ${boxes.join("   ") || "(no box)"}; the boxes stand ${notesFirst ? "above" : "NOT above"} the field for the name; Name = "${name}"`);
		if (alerts.length) say(`      the dialog also says: ${alerts.map(oneLine).join(" / ")}`);
		say(`      ${await lastButton(page)}`);
	},

	"open the picker": async (page) => {
		say('    presses "Add sections"');
		await dialog(page).getByRole("button", { name: "Add sections" }).click();
		await dialog(page).last().getByPlaceholder("Search sections...").waitFor();
	},

	"read the picker": async (page, { keep = false }) => {
		const { title, note, groups } = await readPicker(page);
		if (!groups.length && !note.length) throw new Error("NOTHING FOUND: the picker lists nothing and does not say so");
		say(`      the picker "${title}" shows${note.length ? ` "${note.join(" ")}"` : ":"}`);
		for (const { heading, entries } of groups) {
			say(`        ${heading ?? "(a list without a heading)"}: ${entries.map(({ name, beside, add }) => `${name}${beside.length ? ` <${beside.join(", ")}>` : ""}${add ? "" : " (no Add button)"}`).join("; ")}`);
		}
		if (keep) offeredByPicker = groups.map(({ heading, entries }) => ({ heading, names: entries.map(({ name }) => name) }));
	},

	"search": async (page, { text }) => {
		say(`    searches "${text}"`);
		await dialog(page).last().getByPlaceholder("Search sections...").fill(text);
		await page.waitForTimeout(400);
	},

	"add": async (page, { names }) => {
		for (const name of names) {
			const label = await buttonToAdd(page, name);
			await dialog(page).last().getByRole("button", { name: label, exact: true }).click();
			await page.waitForTimeout(150);
			say(`    presses "${label}"; the picker is ${(await dialog(page).last().getByPlaceholder("Search sections...").count()) ? "still open" : "closed"}`);
		}
	},

	"add every one": async (page) => {
		const labels = await dialog(page).last().locator('button[aria-label^="Add "]').evaluateAll((all) => all.map((one) => one.getAttribute("aria-label")));
		for (const label of mustFind(labels, "the picker offers nothing to add")) await dialog(page).last().getByRole("button", { name: label, exact: true }).click();
		say(`    presses Add once for each of the ${labels.length} charts, from the top`);
	},

	"done": async (page) => {
		say('    presses "Done"');
		await dialog(page).last().getByRole("button", { name: "Done", exact: true }).click();
		await page.waitForTimeout(400);
	},

	"click": async (page, { button }) => {
		const all = dialog(page).getByRole("button", { name: button, exact: true });
		await all.first().waitFor();
		const count = await all.count();
		say(`    clicks "${button}"${count > 1 ? `, the first of ${count} with that name` : ""}`);
		await all.first().click();
		await sayOrder(page);
	},

	"tab to": tabTo,

	"press the key": async (page, { key }) => {
		say(`    pressed the ${key} key`);
		await page.keyboard.press(key);
		await sayOrder(page);
	},

	"press the key on the button": async (page, { key, who = "Alex" }) => {
		say(`    pressed the ${key} key`);
		await page.keyboard.press(key);
		await settle(page);
		if (!answers.has(who)) return;
		await sayAnswer(page, who);
	},

	"click a box": async (page, { label, section }) => {
		say(`    clicks the box "${label}"${section ? ` of ${section}` : ""}`);
		const inside = section ? dialog(page).getByRole("group", { name: section, exact: true }) : dialog(page);
		await inside.getByRole("checkbox", { name: label, exact: true }).click();
		await page.waitForTimeout(150);
	},

	"type the name": async (page, { name }) => {
		say(`    types the name "${name}"`);
		await dialog(page).getByLabel("Name", { exact: true }).fill(name);
	},

	"press": async (page, { button, who = "Alex" }) => {
		say(`    ${who} presses "${button}"`);
		await dialog(page).getByRole("button", { name: button, exact: true }).last().click();
		await settle(page);
		if (button === "Cancel") return;
		await sayAnswer(page, who);
		const left = await dialog(page).count();
		say(`    the dialog is ${left ? "still open" : "closed"}; the address is ${new URL(page.url()).pathname}`);
		if (left) {
			const alerts = await dialog(page).last().locator('[role="alert"]').allInnerTexts();
			say(`    the dialog says: ${alerts.map(oneLine).join(" / ") || "(no message)"}`);
		}
	},

	"open Edit report": async (page) => {
		say('    opens "Edit report"');
		await page.getByRole("button", { name: "Edit report" }).click();
		await dialog(page).getByRole("button", { name: "Add sections" }).waitFor();
	},

	"press on the page": async (page, { button }) => {
		say(`    presses "${button}" on the page`);
		await page.locator("main").first().getByRole("button", { name: button, exact: true }).click();
		await page.waitForTimeout(500);
	},

	"read the question": async (page) =>
		say(`      the dialog shows: ${oneLine(await dialog(page).last().innerText())}`),

	"add a note": async (page, { text, who = "Alex" }) => {
		say(`    ${who} opens the notes, writes "${text}" and presses "Add note"`);
		if (!(await page.getByTestId("report-note-input").first().isVisible())) await page.getByTestId("report-notes-toggle").click();
		await page.getByTestId("report-note-input").first().fill(text);
		await page.getByTestId("save-report-note-button").click();
		await settle(page);
		await sayAnswer(page, who);
	},

	"read the notes": async (page) => {
		const shown = page.getByTestId("report-notes");
		if (!(await shown.locator(".MuiAccordionDetails-root").isVisible())) await page.getByTestId("report-notes-toggle").click();
		await page.waitForTimeout(500);
		say(`      the notes: ${oneLine(await shown.innerText())}`);
	},

	"read the head": async (page) => {
		const main = page.locator("main").first();
		say(`      the name in the path: "${await main.locator("nav").first().innerText().then(oneLine)}"; the header: ${oneLine(await headerOf(page)) || "(none)"}`);
		say(`      buttons beside the name: ${quoted((await buttons(page, main)).filter((name) => /^(Export PDF|Edit report|Delete)/.test(name))) || "none"}`);
	},

	"read the charts": async (page, { waiting = false }) => {
		if (!waiting) await waitForCharts(page);
		const found = await readSections(page);
		say(`      the header: ${oneLine(await headerOf(page)) || "(none)"}`);
		mustFind(found, `the report shows no section; the page says ${await pageText(page)}`).forEach(saySection);
	},

	"read Then & Now": async (page) => readThenAndNow(page),

	/** Lighthouse fills in the history behind some charts in the background, so two looks one after the other would differ. */
	"wait for the history": async (page, { path }) => {
		await goTo(page, path);
		const chips = page.locator('[data-testid^="category-chip-"]');
		await chips.first().waitFor();
		for (const chip of await chips.all()) {
			await chip.click();
			await settle(page);
		}
		const rows = () => ["PercentilesOverTimeSnapshots", "WithinSleSnapshots", "ProcessBehaviorSnapshots", "BlockedCountSnapshots"].map((table) => oneRow(`SELECT count(*) AS held FROM "${table}"`).held).join("/");
		const start = Date.now();
		let [seen, since] = [rows(), Date.now()];
		while (Date.now() - since < 8000 && Date.now() - start < 70000) {
			await page.waitForTimeout(500);
			const now = rows();
			if (now !== seen) [seen, since] = [now, Date.now()];
		}
		say(`    Lighthouse fills in the history behind some charts in the background; ${Date.now() - since < 8000 ? "it was STILL being filled in after 70 s" : "nothing was added to it for 8 s"} (rows held ${seen})`);
	},

	"read the tab": async (page, { path }) => {
		say(`    opens ${path}`);
		await goTo(page, path);
		const chips = page.locator('[data-testid^="category-chip-"]');
		await chips.first().waitFor();
		tab = new Map();
		const groups = [];
		for (const chip of await chips.all()) {
			await chip.click();
			const items = page.locator('[data-testid^="dashboard-item-"]');
			await items.first().waitFor();
			for (const item of await items.all()) await item.scrollIntoViewIfNeeded().catch(() => {});
			await page.waitForFunction(() => !document.querySelector('[data-widget-status="loading"]'), undefined, { timeout: 40000 }).catch(() => say("      after 40 s a chart of the tab is still loading"));
			await settle(page);
			const group = { name: oneLine(await chip.innerText()), large: [], small: 0 };
			for (const item of await items.all()) {
				const box = await item.boundingBox();
				if (box.height < 400) {
					group.small++;
					continue;
				}
				const body = item.locator('[data-testid^="widget-shell-body-"]').first();
				const chart = await body.evaluate(readChart);
				const header = await item.locator('[data-testid^="widget-shell-header-"]').first().innerText().catch(() => "");
				tab.set(chart.key, { ...chart, group: group.name, header: oneLine(header) });
				group.large.push(chart);
			}
			groups.push(group);
		}
		mustFind([...tab.keys()], "the Metrics tab has no large chart");
		for (const { name, large, small } of groups) {
			say(`      group "${name}": ${large.length} large, ${small} smaller. The large ones, by the title each shows: ${large.map(({ ownTitle }) => ownTitle ?? "(no title)").join("; ") || "none"}`);
		}
	},

	/** Beside each other: what the picker calls each chart, the title in the report and the one on the tab, then what is drawn. */
	"compare with the tab": async (page, { brief = false }) => {
		await waitForCharts(page);
		const found = mustFind(await readSections(page), "the report shows no section");
		say(`      the header: ${oneLine(await headerOf(page))}`);
		const names = offeredByPicker.flatMap(({ heading, names: held }) => held.map((name) => ({ name, heading })));
		found.forEach((section, at) => {
			const beside = tab.get(section.key);
			const picked = found.length === names.length ? names[at] : undefined;
			say(`      ${at + 1}. title in the report "${section.title}"${picked ? `, name in the picker "${picked.name}" under "${picked.heading}"` : ""}; on the tab ${beside ? `under "${beside.group}" with the title "${beside.ownTitle ?? "(no title)"}"` : "THERE IS NO SUCH CHART"}`);
			if (!beside) return;
			const [onlyHere, onlyThere] = [differing(section.texts, beside.texts), differing(beside.texts, section.texts)];
			say(`           drawn in the report: ${shapesOf(section.shapes)}; on the tab: ${shapesOf(beside.shapes)}; ${section.texts.length} and ${beside.texts.length} texts; only in the report: ${some(onlyHere, 15) || "none"}; only on the tab: ${some(onlyThere, 15) || "none"}`);
			if (!brief) say(`           texts in the report: ${some(section.texts)}`);
		});
		const there = new Set(found.map(({ key }) => key));
		const missing = [...tab.values()].filter(({ key }) => !there.has(key));
		say(`      large charts of the tab that are not in this report: ${missing.length ? missing.map(({ ownTitle, key }) => ownTitle ?? key).join("; ") : "none"}`);
	},

	"disturb": async (_page, { who = "Alex", query, how, says }) => {
		faults.set(who, query ? [...(faults.get(who) ?? []), { query, how }] : []);
		say(`    ${says ?? (query ? `from now on the question ${query} ${how}` : "from now on every question is answered again")}`);
	},

	"let the held answers through": async (page) => {
		mustFind(heldBack, "no answer was held back");
		say(`    the ${heldBack.length} held answer(s) are let through`);
		faults.clear();
		for (const go of heldBack.splice(0)) await go();
		await settle(page);
	},

	"retry the section": async (page, { title }) => {
		say(`    presses Retry in the section "${title}"`);
		await page.locator(`${REPORT} .MuiPaper-root`).filter({ has: page.locator("h6", { hasText: title }) }).getByRole("button", { name: "Retry" }).click();
		await settle(page);
	},

	"go dark": async (page) => {
		await page.evaluate(() => localStorage.setItem("theme", "dark"));
		await page.reload();
		await reportShown(page);
		say(`    Alex uses Lighthouse in its dark look; the page's ground is ${await page.evaluate(() => getComputedStyle(document.body).backgroundColor)}`);
	},

	"make the PDF": async (page, { path, landscape = false, brief = false, charts = true, only, ends = false }) => {
		const printed = await page.context().newPage();
		// The question that is disturbed is disturbed for the page of the report only; this one is a page of its own.
		await printed.goto(address + path);
		await printed.locator('[data-render-ready="true"]').waitFor({ timeout: 90000 });
		await settle(printed);
		await printed.emulateMedia({ media: "print" });
		printPageText = await printed.locator("body").innerText();
		const rules = await printed.evaluate(() => [...document.styleSheets].flatMap((sheet) => [...sheet.cssRules]).filter((rule) => rule instanceof CSSPageRule).map((rule) => rule.cssText));
		const drawn = charts ? await printedCharts(printed) : [];
		const sheets = await readPdf(printed, { landscape });
		await printed.close();
		say(`      the PDF${landscape ? ", made with the browser's landscape option," : ""} has ${sheets.length} page(s); what the page says about paper: ${[...new Set(rules)].join(" ") || "nothing"}`);
		sheets.forEach(({ size, lines, picture: { corner, dark, edges }, credit }, at) => {
			say(`      -- PDF page ${at + 1} of ${sheets.length}: ${size[0]} mm wide and ${size[1]} mm high; ground #${corner}, ${dark}% of it dark; between the line at the top and the credit, which stands at ${credit} mm, something is drawn from ${edges.top} to ${edges.bottom} mm down and from ${edges.left} to ${edges.right} mm across`);
			const whole = only ? lines.filter((line) => new RegExp(only).test(line)) : brief ? lines.slice(0, 3) : lines;
			const chosen = ends && whole.length > 14 ? [...whole.slice(0, 9), `... ${whole.length - 14} more lines ...`, ...whole.slice(-5)] : whole;
			for (const line of chosen) say(`      | ${line}`);
		});
		if (charts) sayCharts(mustFind(drawn, "the print page has no chart"), sheets);
	},

	"keep the texts": async (page, { file }) => {
		const onThePage = await page.locator("main").first().evaluate((main) =>
			[main.querySelector("[data-report-summary]"), ...main.querySelectorAll("section[aria-labelledby]")]
				.map((part) => part?.innerText ?? "(no summary)").join("\n"));
		writeFileSync(file, JSON.stringify({ page: linesOf(onThePage), PDF: linesOf(printPageText) }));
	},

	"press Export PDF": async (page, { button = "Export PDF", compare = true }) => {
		say(`    Alex presses "${button}"`);
		if (!compare) printPageText = "";
		await page.evaluate(() => {
			globalThis.__prints = 0;
		});
		await page.getByRole("button", { name: button, exact: true }).click();
		await waitForTheExport(page, printPageText);
	},

	"press Retry in the message": async (page) => {
		say("    Alex presses Retry in the message");
		await pressInTheMessage(page, { button: "Retry" });
		await waitForTheExport(page, printPageText);
	},

	"pick reports": pickReports,

	/** New finished items reach the unit the way its tracker would bring them: they stand in its source, then it is refreshed. */
	"change the data": async (_page, { level, number, add }) => {
		const unit = () => oneRow('SELECT "DataRetrievalValue" AS source, "UpdateTime" AS updated FROM "Units" WHERE "LevelId"=? AND "Id"=?', level, number);
		const before = unit();
		const [head, ...rows] = before.source.trim().split(/\r?\n/);
		const columns = head.split(",");
		const closed = columns.indexOf("ClosedDate");
		const [id, name, started] = ["ID", "Name", "StartedDate"].map((column) => columns.indexOf(column));
		const finished = rows.map((row) => row.split(",")).filter((cells) => cells.length === columns.length && cells[closed]);
		const latest = mustFind(finished, "the unit has no finished item to copy").toSorted((one, other) => Date.parse(one[closed]) - Date.parse(other[closed])).at(-1);
		const added = Array.from({ length: add }, (_, at) => latest.with(id, String(990001 + at)).with(name, `Added while examining ${at + 1}`).with(started, latest[closed]).join(","));
		const held = database(false);
		held.prepare('UPDATE "Units" SET "DataRetrievalValue"=? WHERE "LevelId"=? AND "Id"=?').run([before.source.trimEnd(), ...added].join("\n"), level, number);
		held.close();
		const asked = await fetch(`${address}/api/latest/levels/${level}/units/${number}/refresh`, { method: "POST", headers: { "X-Api-Key": details.people.Alex } });
		if (!asked.ok) throw new Error(`the refresh was refused: ${asked.status} ${await asked.text()}`);
		const start = Date.now();
		while (unit().updated === before.updated) {
			if (Date.now() - start > 60000) throw new Error("the unit was not refreshed within 60 s");
			await new Promise((done) => setTimeout(done, 300));
		}
		await new Promise((done) => setTimeout(done, 1500));
		const now = oneRow('SELECT count(*) AS added FROM "WorkItems" WHERE "Name" LIKE \'Added while examining%\'').added;
		if (now !== add) throw new Error(`${now} instead of ${add} new items reached the unit`);
		say(`    ${add} more items, each started and finished on ${latest[closed]}, reached the unit and it was refreshed (last update before ${before.updated}, now ${unit().updated}, in UTC)`);
	},

	"read the row": async (_page, { report }) => {
		const row = oneRow('SELECT "Name" AS name, "TemplateKey" AS type, "TemplatePayloadJson" AS payload FROM "Reports" WHERE "Id"=?', report);
		say(row ? `    stored in the database for report ${report}: name "${row.name}", type "${row.type}", content ${row.payload}` : `    nothing is stored for report ${report}`);
	},

	"read the newest row": async (page) => {
		const { id } = oneRow('SELECT max("Id") AS id FROM "Reports"');
		await VERBS["read the row"](page, { report: id });
	},
};

Object.assign(VERBS, moreVerbs());

await run({
	steps: async () => {
		for (const [verb, more = {}] of details.steps) {
			if (verb === "say") {
				say(more.text);
				continue;
			}
			if (!VERBS[verb]) throw new Error(`there is no step "${verb}"`);
			await VERBS[verb](await pageOf(more.who ?? "Alex"), more);
		}
	},
});
