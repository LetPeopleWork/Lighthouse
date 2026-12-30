// The steps of metrics-reports-screen.mjs that work with what a section is set to, what its chart then draws and the list of
// items under it, and with the same items behind View Data on the Metrics tab.
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { address, buttons, details, dialog, goTo, oneLine, say, settle } from "./report-screen.mjs";

const REPORT = '[data-testid="widget-shell-body-report"]';
const SECTIONS = `${REPORT} [data-testid^="widget-shell-body-"]`;

const mustFind = (found, what) => {
	if (!found || found.length === 0) throw new Error(`NOTHING FOUND: ${what}`);
	return found;
};

const short = (words, most = 12) => `${words.slice(0, most).join(" | ")}${words.length > most ? ` ... and ${words.length - most} more` : ""}`;

// ------------------------------------------------------------------------------------------ the settings in the step Sections

/** Marks the rows of the step Sections, so that each can be found again. */
const markRows = (page) =>
	dialog(page).last().evaluate((element) =>
		[...element.querySelectorAll('button[aria-label^="Remove "]')].map((remove, at) => {
			const row = remove.parentElement.parentElement;
			row.dataset.examineRow = String(at);
			return { name: row.firstElementChild.innerText.trim(), settings: Boolean(row.querySelector('button[aria-label^="Settings of "]')) };
		}));

const rowAt = (page, at) => dialog(page).last().locator(`[data-examine-row="${at}"]`);
const settingsButton = (page, at) => rowAt(page, at).locator('button[aria-label^="Settings of "]');

const openPanels = (page) =>
	dialog(page).last().evaluate((element) =>
		[...element.querySelectorAll('button[aria-label^="Settings of "]')].flatMap((button, at) =>
			button.getAttribute("aria-expanded") === "true" ? [at] : []));

/** The row that is open, and under it what is set. */
const panelOf = (page) => dialog(page).last().locator('[data-examine-row]:has(> div > button[aria-expanded="true"]) > div:last-child');

const openRow = async (page, at) => {
	await markRows(page);
	if ((await settingsButton(page, at).getAttribute("aria-expanded")) !== "true") await settingsButton(page, at).click();
	await page.waitForTimeout(200);
	const panel = panelOf(page);
	await panel.first().waitFor();
	const start = Date.now();
	while ((await panel.locator('[role="progressbar"]').count()) && Date.now() - start < 20000) await page.waitForTimeout(200);
};

/** What the open panel holds, in the order it stands there. */
const readPanel = (panel) =>
	panel.evaluate((element) => {
		const found = [];
		for (const node of element.querySelectorAll('label.MuiFormControlLabel-root, .MuiFormControl-root, legend, .MuiFormLabel-root:not(.MuiInputLabel-root), p, [role="progressbar"]')) {
			if (node.closest("label.MuiFormControlLabel-root") && !node.matches("label.MuiFormControlLabel-root")) continue;
			if (node.matches("label.MuiFormControlLabel-root")) {
				const input = node.querySelector("input");
				const mark = input.type === "radio" ? (input.checked ? "(o)" : "( )") : input.checked ? "[x]" : "[ ]";
				found.push({ words: `${mark} ${node.innerText.trim()}${input.disabled ? " (greyed out)" : ""}` });
			} else if (node.matches(".MuiFormControl-root")) {
				if (node.querySelector(".MuiFormControl-root, label.MuiFormControlLabel-root")) continue;
				const label = node.querySelector(".MuiInputLabel-root")?.innerText.trim() ?? node.querySelector("input")?.getAttribute("aria-label") ?? "field";
				const list = node.querySelector('[role="combobox"]');
				const value = list ? list.innerText.replaceAll("\u200b", "").trim() : node.querySelector("input")?.value;
				const note = node.querySelector(".MuiFormHelperText-root")?.innerText;
				found.push({ words: `${label} = "${value ?? ""}"${note ? ` (says: ${note})` : ""}`, list: list ? label : undefined });
			} else if (node.matches('[role="progressbar"]')) {
				found.push({ words: "a spinner" });
			} else if (!node.closest(".MuiFormControl-root") && !node.classList.contains("MuiFormHelperText-root")) {
				found.push({ words: `${node.innerText.trim()}${node.matches("p") ? "" : ":"}` });
			}
		}
		return found;
	});

const listIn = (panel, label) =>
	panel.locator(".MuiFormControl-root").filter({ has: panel.page().locator(".MuiInputLabel-root", { hasText: label }) }).locator('[role="combobox"]').first();

const closeList = async (page) => {
	await page.keyboard.press("Escape");
	await page.locator('[role="listbox"]').waitFor({ state: "detached" });
};

const choicesOf = async (page, panel, label) => {
	await listIn(panel, label).click();
	const choices = await page.locator('[role="option"]').evaluateAll((all) => all.map((one) => `${one.innerText.trim()}${one.getAttribute("aria-disabled") === "true" ? " (greyed out)" : ""}`));
	await closeList(page);
	return choices;
};

const describePanel = async (page, { choices = true } = {}) => {
	const panel = panelOf(page);
	const held = await readPanel(panel);
	const words = [];
	for (const { words: one, list } of held) words.push(list && choices ? `${one} of {${(await choicesOf(page, panel, list)).join(" | ")}}` : one);
	return words.join("; ");
};

let firstWalk = new Map();

// -------------------------------------------------------------------------------------------- what a report's charts draw

const waitForSections = async (page) => {
	const start = Date.now();
	let busy = 1;
	while (busy && Date.now() - start < 40000) {
		for (const body of await page.locator(SECTIONS).all()) await body.scrollIntoViewIfNeeded().catch(() => {});
		await page.waitForTimeout(500);
		busy = await page.locator(`${REPORT} [role="progressbar"]`).count();
	}
	await settle(page);
	if (busy) say(`      after 40 s ${busy} spinner(s) are still on the page`);
	await page.evaluate(() => window.scrollTo(0, 0));
};

/** One section: its title, what its chart draws and says, and what of it a pointer would take for something to press. */
const drawnIn = (body) =>
	body.evaluate((element) => {
		const paper = element.closest(".MuiPaper-root");
		const seen = (one) => one.checkVisibility({ visibilityProperty: true });
		const words = (all) => [...all].filter(seen).map((one) => one.textContent.replaceAll("\u200b", "").replaceAll(/\s+/g, " ").trim()).filter(Boolean);
		const shapes = {};
		for (const shape of element.querySelectorAll("svg path, svg rect, svg circle, svg line")) {
			if (shape.closest(".MuiSvgIcon-root") || !seen(shape)) continue;
			shapes[shape.tagName.toLowerCase()] = (shapes[shape.tagName.toLowerCase()] ?? 0) + 1;
		}
		const inBody = element.querySelectorAll('button, [role="button"], [role="switch"], [role="checkbox"], [role="combobox"], [role="tab"], input, select, .MuiChip-clickable');
		// A mark that can be opened is a button too; how many there are says nothing about what can be switched.
		const isMark = (one) => one.getAttribute("aria-label")?.startsWith("View ");
		const controls = [...inBody].filter((one) => seen(one) && !isMark(one)).map((one) => {
			const name = one.getAttribute("aria-label") ?? (one.closest("label")?.innerText || one.innerText || one.textContent).replaceAll("\u200b", "").trim();
			const state = one.getAttribute("aria-pressed") ?? one.getAttribute("aria-checked") ?? (one.type === "checkbox" ? String(one.checked) : null);
			return `${name || one.tagName.toLowerCase()}${state === null ? "" : ` (${state === "true" ? "on" : "off"})`}`;
		});
		return {
			title: paper.querySelector("h6").innerText.trim(),
			legend: words(element.querySelectorAll(".MuiChartsLegend-root li, .MuiChip-root")),
			reference: words(element.querySelectorAll(".MuiChartsReferenceLine-root")),
			referenceCount: [...element.querySelectorAll(".MuiChartsReferenceLine-root")].filter(seen).length,
			shapes: Object.entries(shapes).map(([kind, count]) => `${count} ${kind}`).join(", ") || "no shape",
			controls,
			marks: [...inBody].filter((one) => seen(one) && isMark(one)).length,
			texts: words(element.querySelectorAll("svg text")),
			messages: words(element.querySelectorAll('p, [role="alert"], .MuiAlert-message')).filter((one) => !/^\d+$/.test(one)),
			hasTable: Boolean(paper.querySelector("table")),
			chartStands: element.getBoundingClientRect().height > 200,
		};
	});

const sayDrawn = (held) => {
	const lines = held.map(({ title, legend, reference, referenceCount, shapes, controls, marks, messages, hasTable }, at) => {
		const parts = [
			`${at + 1}. "${title}": ${shapes}`,
			`legend: ${short(legend) || "none"}`,
			`${referenceCount} reference line(s)${reference.length ? ` (${short(reference)})` : ""}`,
			`controls in the chart: ${short(controls) || "none"}`,
		];
		if (marks) parts.push(`${marks} marks that open items`);
		if (messages.length) parts.push(`words: ${short(messages, 4)}`);
		if (hasTable) parts.push("a table below");
		return `      ${parts.join("; ")}`;
	});
	for (const line of lines) say(line);
};

// Kept in a file, because the next look can be taken by another start of this script.
const keptDrawn = () => join(tmpdir(), "drawn.json");
const lastDrawn = () => (existsSync(keptDrawn()) ? JSON.parse(readFileSync(keptDrawn(), "utf8")) : []);

const drawnSections = async (page) => {
	await waitForSections(page);
	const held = [];
	for (const body of await page.locator(SECTIONS).all()) held.push(await drawnIn(body));
	return mustFind(held, `the report shows no section; the page says ${oneLine(await page.locator("main").first().innerText())}`);
};

const MARKS = 'svg circle, svg [class*="BarElement"], svg [class*="MarkElement"], svg rect';

/** A mark of the chart near the middle of those drawn, or nothing. */
const aMarkIn = async (body) => {
	const shown = [];
	for (const mark of await body.locator(MARKS).all()) {
		const box = await mark.boundingBox();
		if (box && box.width > 2 && box.height > 2) shown.push(mark);
		if (shown.length > 30) break;
	}
	return shown[Math.floor(shown.length / 2)];
};

const dialogSummary = async (page) => {
	const box = page.getByRole("dialog").last();
	await box.waitFor();
	await settle(page);
	const title = await box.locator("h2").first().innerText().catch(() => "(no title)");
	const rows = await box.locator('.MuiDataGrid-row').evaluateAll((all) => all.map((row) => [...row.querySelectorAll(".MuiDataGrid-cell")].map((cell) => cell.innerText.trim()).filter(Boolean).slice(0, 4).join(", ")));
	const footer = await box.locator(".MuiTablePagination-displayedRows").innerText().catch(() => "");
	return `a dialog "${oneLine(title)}" with ${footer || `${rows.length} row(s)`}: ${short(rows, 2) || "(none)"}`;
};

// ------------------------------------------------------------------------------------------------------- the lists

let listed = [];

const listOf = (body) =>
	body.evaluate((element) => {
		const paper = element.closest(".MuiPaper-root");
		// A chart can draw a table of its own above it, so the list is the last one.
		const table = [...paper.querySelectorAll("table")].at(-1);
		const all = [...paper.querySelectorAll("p")].filter((one) => !one.closest("table"));
		const chart = [...element.querySelectorAll("svg")].some((svg) => !svg.closest(".MuiSvgIcon-root") && svg.getBoundingClientRect().height > 100);
		// Where nothing is drawn, whatever the section says instead counts, not only what a list says.
		const isOfAList = (one) => (!chart && !table) || / of \d+ |^No .* match|not shown|Could not load|you can't open/.test(one);
		return {
			key: element.dataset.testid.replace("widget-shell-body-", ""),
			title: paper.querySelector("h6").innerText.trim(),
			chart,
			said: [...new Set(all.map((one) => one.innerText.trim().replace(/\s+/g, " ")).filter((one) => one && isOfAList(one)))],
			header: table ? [...table.querySelectorAll("thead th")].map((cell) => cell.innerText.trim()) : null,
			rows: table ? [...table.querySelectorAll("tbody tr")].map((row) => [...row.cells].map((cell) => cell.innerText.trim())) : [],
			wider: table ? Math.round(table.getBoundingClientRect().width - paper.getBoundingClientRect().width) : 0,
		};
	});

const readListed = async (page) => {
	await waitForSections(page);
	const held = [];
	for (const body of await page.locator(SECTIONS).all()) held.push(await listOf(body));
	return mustFind(held, "the report shows no section");
};

const rowWords = (row) => `(${row.map((cell) => cell || "-").join(", ")})`;

/** The rows of a table: all of a short one, the start and the end of a long one. */
const someRows = (rows, first, last) =>
	rows.length <= first + last ? rows.map(rowWords).join(" ") : `${rows.slice(0, first).map(rowWords).join(" ")} ... ${last ? rows.slice(-last).map(rowWords).join(" ") : ""}`;

const csvRows = (text) => {
	const rows = [[]];
	let cell = "";
	let quoted = false;
	for (let at = 0; at < text.length; at++) {
		const sign = text[at];
		if (quoted) {
			if (sign !== '"') cell += sign;
			else if (text[at + 1] === '"') cell += text[++at];
			else quoted = false;
		} else if (sign === '"') quoted = true;
		else if (sign === "," || sign === ";" || sign === "\n") {
			rows.at(-1).push(cell.trim());
			cell = "";
			if (sign === "\n") rows.push([]);
		} else if (sign !== "\r") cell += sign;
	}
	rows.at(-1).push(cell.trim());
	return rows.filter((row) => row.some(Boolean));
};

/** The rows of the open View Data, all of them, as its own export to CSV writes them. */
const exported = async (page) => {
	const box = page.getByRole("dialog").last();
	await box.waitFor();
	await settle(page);
	const button = box.getByTestId("export-button");
	if (!(await button.count())) return { nothing: oneLine(await box.innerText()) };
	const [download] = await Promise.all([page.waitForEvent("download"), button.first().click()]);
	const [header, ...rows] = csvRows(readFileSync(await download.path(), "utf8").replace(/^\ufeff/, ""));
	return { header, rows, under: (await box.getByText(/you can't open/).allInnerTexts()).join(" ") };
};

const differences = (first, second) => {
	const rest = [...second];
	return first.filter((one) => {
		const at = rest.indexOf(one);
		if (at >= 0) rest.splice(at, 1);
		return at < 0;
	});
};

/** The list's rows beside those of View Data, matched by the column both have. */
const beside = (list, data) => {
	const shared = ["ID", "Name"].find((name) => list.header?.includes(name) && data.header.includes(name));
	if (!shared) return "no column names the items in both, so only the numbers of rows can be compared";
	const [here, there] = [list.rows.map((row) => row[list.header.indexOf(shared)]), data.rows.map((row) => row[data.header.indexOf(shared)])];
	const [onlyHere, onlyThere] = [differences(here, there), differences(there, here)];
	return `matched by ${shared}: only in the report's list: ${short(onlyHere, 5) || "none"}; only in View Data: ${short(onlyThere, 5) || "none"}`;
};

const openTab = async (page, path) => {
	await goTo(page, path);
	const chips = page.locator('[data-testid^="category-chip-"]');
	await chips.first().waitFor();
	return chips.all();
};

const loaded = async (page) => {
	const items = page.locator('[data-testid^="dashboard-item-"]');
	await items.first().waitFor();
	for (const item of await items.all()) await item.scrollIntoViewIfNeeded().catch(() => {});
	await page.waitForFunction(() => !document.querySelector('[data-widget-status="loading"]'), undefined, { timeout: 40000 }).catch(() => say("      after 40 s a chart of the tab is still loading"));
	await settle(page);
	return items.all();
};

export const moreVerbs = () => ({
	/** Opens the settings of every section in turn, from the top, without closing any by hand. */
	"walk settings": async (page, { level, against }) => {
		const rows = mustFind(await markRows(page), "the step has no section");
		const held = new Map();
		let most = 0;
		for (const [at, { name, settings }] of rows.entries()) {
			if (!settings) {
				held.set(name, "no settings button");
				continue;
			}
			await settingsButton(page, at).click();
			await page.waitForTimeout(150);
			await openRow(page, at);
			most = Math.max(most, (await openPanels(page)).length);
			held.set(name, await describePanel(page));
		}
		const other = against ? firstWalk.get(against) : undefined;
		const same = [];
		for (const [name, words] of held) {
			if (other?.get(name) === words) same.push(name);
			else say(`      ${name}: ${words}`);
		}
		if (other) {
			say(`      set up word for word as on level ${against}: ${same.join(", ") || "none"}`);
			say(`      offered on level ${against} and not here: ${[...other.keys()].filter((name) => !held.has(name)).join(", ") || "none"}`);
		}
		firstWalk.set(level, held);
		say(`      ${rows.length} sections, each opened in turn; the most that were open at one time: ${most}; dialogs on the page: ${await dialog(page).count()}`);
	},

	/** Opens every section in turn and ticks "Show list" where there is such a box, to see what a new list starts with. */
	"walk lists": async (page) => {
		const rows = mustFind(await markRows(page), "the step has no section");
		for (const [at, { name }] of rows.entries()) {
			await openRow(page, at);
			const panel = panelOf(page);
			const box = panel.locator("label.MuiFormControlLabel-root").filter({ hasText: /^Show list$/ }).locator("input");
			if (!(await box.count())) {
				say(`      ${name}: no box "Show list"`);
				continue;
			}
			await box.check();
			await page.waitForTimeout(150);
			const start = Date.now();
			while ((await panel.getByText(/Loading the additional fields/).count()) && Date.now() - start < 20000) await page.waitForTimeout(200);
			const held = (await readPanel(panel)).filter(({ words }) => /Columns|Order by|^\(|Show:|Number of rows/.test(words));
			say(`      ${name}: a new list has ${held.map(({ words }) => words).join("; ")}; columns offered {${(await choicesOf(page, panel, "Columns")).join(" | ")}}`);
		}
	},

	"start from": async (page, { name }) => {
		const group = dialog(page).getByRole("radiogroup", { name: "Start from" });
		if (!(await group.count())) throw new Error('NOTHING FOUND: the step offers no "Start from"');
		const offered = await group.locator("label").allInnerTexts();
		await group.getByRole("radio", { name, exact: true }).click();
		await page.waitForTimeout(300);
		say(`    "Start from" offers ${offered.join(" | ")}; clicks "${name}"`);
	},

	/** Opens every section in turn and prints what each one holds. */
	"read every setting": async (page) => {
		const rows = await markRows(page);
		for (const [at, { name }] of rows.entries()) {
			await openRow(page, at);
			say(`        ${name}: ${await describePanel(page, { choices: false })}`);
		}
		if (rows.length) await settingsButton(page, rows.length - 1).click();
	},

	"take a right away": async (_page, { path }) => {
		const answer = await fetch(`${address}${path}`, { method: "DELETE", headers: { "X-Api-Key": details.people.Alex } });
		if (!answer.ok) throw new Error(`taking the right away was refused: ${answer.status}`);
		say(`    meanwhile Alex takes the right away: DELETE ${path}, status ${answer.status}`);
	},

	"open and close": async (page, { first, second }) => {
		const rows = await markRows(page);
		const state = async (what) => say(`      ${what}: open now are ${(await openPanels(page)).map((at) => `the settings of row ${at + 1}`).join(" and ") || "none"}`);
		for (const [at, what] of [[first, "presses"], [second, "then presses"], [second, "presses once more"]]) {
			await settingsButton(page, at - 1).click();
			await page.waitForTimeout(150);
			await state(`${what} "Settings of ${rows[at - 1].name}" (row ${at})`);
		}
	},

	"settings of": async (page, { row }) => {
		const rows = await markRows(page);
		say(`    opens the settings of row ${row}, ${rows[row - 1]?.name}`);
		await openRow(page, row - 1);
	},

	"read open settings": async (page, { choices = false }) => say(`      ${await describePanel(page, { choices })}`),

	"tick": async (page, { label }) => {
		const box = panelOf(page).locator("label.MuiFormControlLabel-root").filter({ hasText: new RegExp(`^${label}$`) }).locator("input").first();
		if (await box.isDisabled()) {
			say(`    "${label}" is greyed out and cannot be pressed`);
			return;
		}
		await box.click();
		await page.waitForTimeout(200);
		say(`    clicks "${label}"; it is now ${(await box.isChecked()) ? "ticked" : "not ticked"}`);
	},

	"choose": async (page, { label, options }) => {
		await listIn(panelOf(page), label).click();
		const several = (await page.locator('[role="listbox"]').getAttribute("aria-multiselectable")) === "true";
		for (const option of options) {
			await page.getByRole("option", { name: option, exact: true }).click();
			await page.waitForTimeout(150);
		}
		// A list of one choice closes by itself; pressing Escape on it while it goes would close the whole dialog.
		if (several) await closeList(page);
		else await page.locator('[role="listbox"]').waitFor({ state: "detached" });
		say(`    in "${label}" clicks ${options.map((one) => `"${one}"`).join(", ")}; it now reads "${oneLine(await listIn(panelOf(page), label).innerText())}"`);
	},

	"rows to show": async (page, { count }) => {
		await panelOf(page).getByLabel("Number of rows").fill(String(count));
		await page.waitForTimeout(200);
		say(`    types ${count} as the number of rows`);
	},

	"title": async (page, { words }) => {
		await panelOf(page).getByLabel("Title").fill(words);
		say(words ? `    types the title "${words}"` : "    empties the title");
	},

	"read step names": async (page) => say(`      the step names its rows: ${(await markRows(page)).map(({ name }, at) => `${at + 1}. ${name}`).join("; ")}`),

	"read drawn": async (page, { keep = false, against = false }) => {
		const held = await drawnSections(page);
		if (against) {
			const before = lastDrawn();
			mustFind(before, "no look was kept to compare with");
			const changed = held.flatMap((section, at) => {
				const members = Object.keys(section).filter((member) => JSON.stringify(section[member]) !== JSON.stringify(before[at]?.[member]));
				return members.length ? [{ at, members }] : [];
			});
			say(`      ${held.length} sections now and ${before.length} at the look kept before; read differently: ${changed.map(({ at, members }) => `section ${at + 1} (${members.join(", ")})`).join("; ") || "none of them, in title, legend, lines, shapes, controls, marks, texts in the drawing and words"}`);
			for (const { at, members } of changed) {
				for (const member of members) say(`        section ${at + 1}, ${member}: before ${JSON.stringify(before[at]?.[member])?.slice(0, 150)}; now ${JSON.stringify(held[at][member]).slice(0, 150)}`);
			}
		} else {
			sayDrawn(held);
		}
		if (keep) writeFileSync(keptDrawn(), JSON.stringify(held));
	},

	/** Presses every entry of every legend and says whether the drawing changed by it. */
	"press the legends": async (page) => {
		await waitForSections(page);
		for (const body of await page.locator(SECTIONS).all()) {
			const entries = await body.locator(".MuiChartsLegend-root li, .MuiChip-root").all();
			const { title } = await drawnIn(body);
			if (!entries.length) continue;
			const results = [];
			for (const entry of entries) {
				if (!(await entry.isVisible())) continue;
				const name = oneLine(await entry.innerText());
				const cursor = await entry.evaluate((one) => getComputedStyle(one).cursor);
				const before = JSON.stringify(await drawnIn(body));
				await entry.click({ force: true });
				await page.waitForTimeout(350);
				const same = before === JSON.stringify(await drawnIn(body));
				const opened = await page.getByRole("dialog").count();
				results.push(`"${name}" (pointer ${cursor}): ${same ? "same drawing" : "the drawing CHANGED"}${opened ? ", a dialog opened" : ""}`);
				if (opened) await page.keyboard.press("Escape");
			}
			say(`      "${title}", legend entries pressed one by one: ${results.join("; ")}`);
		}
	},

	"hover and click the points": async (page) => {
		await waitForSections(page);
		for (const body of await page.locator(SECTIONS).all()) {
			const { title, chartStands } = await drawnIn(body);
			await body.scrollIntoViewIfNeeded();
			const mark = chartStands ? await aMarkIn(body) : undefined;
			if (!mark) {
				say(`      "${title}": no point or bar found to point at`);
				continue;
			}
			await mark.hover({ force: true });
			await page.waitForTimeout(500);
			const tips = await page.locator('[role="tooltip"], .MuiChartsTooltip-root').allInnerTexts();
			await mark.click({ force: true });
			await page.waitForTimeout(600);
			const opened = (await page.getByRole("dialog").count()) ? await dialogSummary(page) : "no dialog";
			say(`      "${title}": pointing at a mark shows "${oneLine(tips.join(" ")).slice(0, 160) || "nothing"}"; clicking it opens ${opened}`);
			if (opened !== "no dialog") {
				await page.keyboard.press("Escape");
				await page.getByRole("dialog").first().waitFor({ state: "detached" });
			}
			await page.mouse.move(0, 0);
		}
	},

	"read lists": async (page, { first = 6, last = 3, keep = false }) => {
		const held = await readListed(page);
		if (keep) listed = held;
		for (const [at, { title, chart, said, header, rows, wider }] of held.entries()) {
			say(`      ${at + 1}. "${title}": ${chart ? "a chart" : "no chart"}; ${header ? `a list with the columns ${header.join(" | ")}; ${rows.length} row(s)` : "no list"}${said.length ? `; it says "${said.join(" / ")}"` : ""}${wider > 1 ? `; the table is ${wider} px WIDER than its section` : ""}`);
			if (rows.length) say(`           ${someRows(rows, first, last)}`);
		}
	},

	/** Opens View Data on the Metrics tab for each chart of the report as last read, and puts its rows beside the list's. */
	"view data on the tab": async (page, { path }) => {
		const waiting = new Map(mustFind(listed, "no list was read before").map((list) => [list.key, list]));
		say(`    opens ${path}, and View Data of each chart the report has a list for`);
		for (const chip of await openTab(page, path)) {
			await chip.click();
			await loaded(page);
			for (const [key, list] of waiting) {
				const button = page.getByTestId(`widget-view-data-${key}`);
				if (!(await button.count())) continue;
				waiting.delete(key);
				await button.click();
				const data = await exported(page);
				if (data.nothing) say(`      "${list.title}": View Data shows no table: ${data.nothing}; the report's list has ${list.rows.length} row(s)`);
				else {
					say(`      "${list.title}": View Data has ${data.rows.length} row(s)${data.under ? ` and says "${data.under}"` : ""}, columns ${data.header.join(" | ")}; the report's list has ${list.rows.length}; ${beside(list, data)}`);
				}
				await page.keyboard.press("Escape");
				await page.getByRole("dialog").first().waitFor({ state: "detached" });
			}
		}
		if (waiting.size) say(`      no View Data button on the tab for: ${[...waiting.values()].map(({ title }) => title).join(", ")}`);
	},

	"wait": (page, { seconds }) => page.waitForTimeout(seconds * 1000),

	/** What the Metrics tab lets the reader change, chart by chart. */
	"read the controls of the tab": async (page, { path, brief = false, keep = false, against = false }) => {
		say(`    opens ${path}`);
		const seen = [];
		for (const chip of await openTab(page, path)) {
			await chip.click();
			// A pointer resting on a chart opens its bubble, which would count as a word of the chart.
			await page.mouse.move(0, 0);
			const lines = [];
			for (const item of await loaded(page)) {
				const body = item.locator('[data-testid^="widget-shell-body-"]').first();
				const header = item.locator('[data-testid^="widget-shell-header-"]').first();
				if (!(await body.count())) continue;
				const key = (await body.getAttribute("data-testid")).replace("widget-shell-body-", "");
				const { controls, legend, referenceCount, references, shapes, texts, marks } = await body.evaluate((element) => {
					const visible = (one) => one.checkVisibility({ visibilityProperty: true });
					const names = (selector) => [...element.querySelectorAll(selector)].filter(visible).map((one) => {
						const state = one.getAttribute("aria-pressed") ?? one.getAttribute("aria-checked") ?? (one.type === "checkbox" ? String(one.checked) : null);
						const name = one.getAttribute("aria-label") ?? (one.closest("label")?.innerText || one.textContent).replaceAll("\u200b", "").trim();
						return `${name}${state === null ? "" : ` (${state === "true" ? "on" : "off"})`}`;
					});
					// A mark that can be opened is a button too; how many there are says nothing about what can be switched.
					return {
						marks: names('[aria-label^="View "]').length,
						controls: names('button, [role="button"], [role="switch"], [role="checkbox"], [role="combobox"], input, .MuiChip-clickable').filter((name) => name && !name.startsWith("View ")).map((name) => (name.length > 40 ? `${name.slice(0, 40)}...` : name)),
						legend: names(".MuiChartsLegend-root li, .MuiChip-root").map((name) => (name.length > 40 ? `${name.slice(0, 40)}...` : name)),
						referenceCount: element.querySelectorAll(".MuiChartsReferenceLine-root").length,
						references: [...element.querySelectorAll(".MuiChartsReferenceLine-root")].filter(visible).map((one) => one.textContent.trim()).filter(Boolean),
						shapes: element.querySelectorAll("svg path, svg rect, svg circle, svg line").length,
						texts: element.innerText.trim().replace(/\s+/g, " "),
					};
				});
				const title = oneLine(await header.innerText().catch(() => ""));
				seen.push({ key, controls, legend, referenceCount, references, shapes, texts, title, buttons: await buttons(page, header) });
				if (controls.length || legend.length) lines.push(`        ${key}: controls ${short(controls) || "none"}; legend ${short(legend) || "none"}; ${referenceCount} reference line(s)${references.length ? ` (${short(references)})` : ""}${marks ? `; ${marks} marks that open items` : ""}`);
			}
			if (!brief) {
				say(`      group "${oneLine(await chip.innerText())}":`);
				for (const line of lines) say(line);
			}
		}
		mustFind(seen, "the Metrics tab shows no chart");
		const kept = join(tmpdir(), "tab.json");
		const before = against ? JSON.parse(readFileSync(kept, "utf8")) : [];
		if (keep) writeFileSync(kept, JSON.stringify(seen));
		if (against) {
			const changed = seen.flatMap((one, at) => Object.keys(one).filter((part) => JSON.stringify(one[part]) !== JSON.stringify(before[at]?.[part])).map((part) => `        ${one.key}, ${part}: before ${JSON.stringify(before[at]?.[part])?.slice(0, 300)}; now ${JSON.stringify(one[part])?.slice(0, 300)}`));
			say(`      ${seen.length} widgets now and ${before.length} at the look kept before; read differently in controls, their state, legend, lines, shapes, texts, title or buttons:${changed.length ? `\n${changed.join("\n")}` : " none of them"}`);
		}
		return seen;
	},
});
