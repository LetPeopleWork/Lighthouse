// Does what a person does with the sections, numbers and notes choice of a report in a real browser, step by step, and
// prints what the page then shows. Started by report-sections-show.py with the scenario "steps", whose details are
// people: each person's name and API key; steps: [what to do, its details], where "who" names the person, Alex if none.
import { execFileSync } from "node:child_process";
import { mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { DatabaseSync } from "node:sqlite";
import {
	address, details, dialog, goTo, next, oneLine, open, openWizard, reportShown, run, say, settle,
} from "./report-screen.mjs";

const pages = new Map();
const answers = new Map();
/** How the server's answers to one of a person's questions are disturbed, per person. */
const faults = new Map();

const FAULTS = {
	"answers 500": (route) => route.fulfill({ status: 500 }),
	"breaks the connection": (route) => route.abort("connectionreset"),
	"answers after 5 seconds": async (route) => {
		await new Promise((done) => setTimeout(done, 5000));
		await route.continue().catch(() => {});
	},
	"never answers": () => {},
};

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
			if (came.outcomes)
				return `refusal ${JSON.stringify(came.refusal)}, outcomes ${JSON.stringify(came.outcomes)}`;
			return `refusal ${JSON.stringify(came.refusal)}, report ${came.report?.id ?? "none"}`;
		});
		const { report, edit, ...rest } = variables;
		answers.set(who, [
			`    the page sent ${change} for ${JSON.stringify(rest)} with ${JSON.stringify(report ?? edit)}`,
			`    it received status ${answer.status()}, ${await payload}`,
		]);
	});
	await page.route("**/api/graphql", async (route) => {
		const sent = JSON.parse(route.request().postData());
		const fault = faults.get(who);
		const isMeant =
			fault &&
			new RegExp(`query ${fault.query}\\b`).test(sent.query) &&
			(!fault.report || sent.variables.id === fault.report);
		return isMeant ? FAULTS[fault.how](route) : route.fallback();
	});
	return page;
};

const sayAnswer = (who) => {
	for (const line of answers.get(who) ?? ["    the page sent no change to the server"]) say(line);
	answers.delete(who);
};

const box = (label, { ticked, greyed }) =>
	`[${ticked ? "x" : " "}] ${label}${greyed ? " (greyed out)" : ""}`;

/** Every row of the step in order: its name, its numbers, its arrow buttons, its message, and the boxes below the rows. */
const readStep = (page) =>
	dialog(page)
		.last()
		.evaluate((element) => {
			const boxOf = (input) => ({
				label: input.closest("label").innerText.trim(),
				ticked: input.checked,
				greyed: input.disabled,
			});
			const rows = [...element.querySelectorAll('button[aria-label^="Move "][aria-label$=" up"]')].map((up) => {
				const row = up.parentElement.parentElement;
				const [name, ...numbers] = [...row.querySelectorAll('input[type="checkbox"]')].map(boxOf);
				const down = up.nextElementSibling;
				return {
					name,
					numbers,
					up: !up.disabled,
					down: !down.disabled,
					says: [...row.querySelectorAll("p")].map((line) => line.innerText.trim()),
				};
			});
			const inRows = new Set(rows.flatMap(({ name, numbers }) => [name, ...numbers].map(({ label }) => label)));
			const others = [...element.querySelectorAll('input[type="checkbox"]')].map(boxOf).filter(({ label }) => !inRows.has(label));
			return {
				rows,
				others,
				says: [...element.querySelectorAll("p.Mui-error")].map((line) => line.innerText.trim()),
				alerts: [...element.querySelectorAll('[role="alert"]')].map((alert) => alert.innerText.trim()),
				spoken: element.querySelector('[role="status"]')?.textContent ?? "",
				name: element.querySelector('input[type="text"]')?.value,
			};
		});

const lastButton = async (page) => {
	const button = dialog(page).last().getByRole("button", { name: /^(Next|Create|Save)$/ }).last();
	return `"${await button.innerText()}" ${(await button.isDisabled()) ? "is greyed out and cannot be pressed" : "can be pressed"}`;
};

const focusOf = (page) =>
	page.evaluate(() => {
		const at = document.activeElement;
		if (!at || at === document.body) return "nowhere (the page itself)";
		const name =
			at.getAttribute("aria-label") ??
			at.closest("label")?.innerText.trim() ??
			at.innerText?.trim().split("\n")[0];
		return `${at.type === "checkbox" ? "the box" : at.tagName === "BUTTON" ? "the button" : `a ${at.tagName.toLowerCase()}`} "${name}"`;
	});

const sayMoved = async (page) => {
	await page.waitForTimeout(250);
	const { rows, spoken } = await readStep(page);
	const greyed = rows.flatMap(({ name, up, down }) => [
		...(up ? [] : [`Move ${name.label} up`]),
		...(down ? [] : [`Move ${name.label} down`]),
	]);
	say(`      order now: ${rows.map(({ name }) => name.label).join(", ")}`);
	say(`      the keyboard is on ${await focusOf(page)}; the text for screen readers is "${spoken}"; greyed out: ${greyed.join(", ")}`);
};

const anArrow = (page) => dialog(page).getByRole("button", { name: /^Move .* up$/ }).first();

/** Goes on from the first step of a new report to the step with the sections. */
const toTheSections = async (page) => {
	await next(page).click();
	await dialog(page).getByLabel("Then ends on").waitFor();
	await next(page).click();
	await anArrow(page).waitFor();
};

/** The lines of a real PDF of a print page, page by page, as a PDF reader would copy them. */
const pdfPages = async (page) => {
	const folder = mkdtempSync(join(tmpdir(), "report-sections-pdf."));
	try {
		const file = join(folder, "report.pdf");
		await page.pdf({ path: file, preferCSSPageSize: true, printBackground: true });
		const text = execFileSync("pdftotext", ["-layout", file, "-"], { encoding: "utf8" });
		return text.split("\f").slice(0, -1).map((one) =>
			one.split("\n").map((line) => line.trim().replace(/ {4,}/g, "    ")).filter(Boolean));
	} finally {
		rmSync(folder, { recursive: true, force: true });
	}
};

const linesOf = (text) =>
	text.split("\n").map((line) => line.trim()).filter((line) => line && !/Produced \d/.test(line));

let printPageText = "";

/** What the page says beside its content: the messages at its edge and any dialog, each with its buttons. */
const messagesOf = (page) =>
	page.evaluate(() =>
		[...document.querySelectorAll('.MuiSnackbar-root, [role="dialog"]')]
			.filter((element) => element.checkVisibility())
			.map((element) => element.innerText.trim().replace(/\s*\n\s*/g, " / ")));

const VERBS = {
	"open the report": async (page, { path }) => {
		await goTo(page, path);
		await reportShown(page);
	},

	"read the report": async (page, { only }) => {
		const shown = await page.locator("main").first().evaluate((main) => ({
			summary: main.querySelector("[data-report-summary]")?.innerText ?? "",
			panels: [...main.querySelectorAll("section[aria-labelledby]")].map((panel) => panel.innerText),
		}));
		if (!shown.summary) {
			say(`    the page shows: ${oneLine(await page.locator("main").first().innerText())}`);
			return;
		}
		if (!only) say(`      ${oneLine(shown.summary)}`);
		for (const panel of shown.panels) {
			if (!only || oneLine(panel).startsWith(only)) say(`      ${oneLine(panel)}`);
		}
	},

	"make the PDF": async (page, { path }) => {
		const printed = await page.context().newPage();
		await printed.goto(address + path);
		await printed.locator('[data-render-ready="true"]').waitFor({ timeout: 20000 }).catch(() => {});
		await settle(printed);
		// What is only for the screen, such as the way back, is not on paper.
		await printed.emulateMedia({ media: "print" });
		printPageText = await printed.locator("body").innerText();
		const sheets = await pdfPages(printed);
		sheets.forEach((lines, at) => {
			say(`      -- PDF page ${at + 1} of ${sheets.length}`);
			for (const line of lines) say(`      | ${line}`);
		});
		await printed.close();
	},

	"keep the texts": async (page, { file }) => {
		const onThePage = await page.locator("main").first().evaluate((main) =>
			[main.querySelector("[data-report-summary]"), ...main.querySelectorAll("section[aria-labelledby]")]
				.map((part) => part?.innerText ?? "(no summary)").join("\n"));
		writeFileSync(file, JSON.stringify({ page: linesOf(onThePage), PDF: linesOf(printPageText) }));
	},

	"press Export PDF": async (page, { button = "Export PDF" }) => {
		await page.evaluate(() => {
			globalThis.__prints = 0;
		});
		await page.getByRole("button", { name: button, exact: true }).click();
		await VERBS["wait for the export"](page);
	},

	"wait for the export": async (page) => {
		const start = Date.now();
		let seen = "";
		let prints = 0;
		let messages = [];
		while (Date.now() - start < 45000 && !prints && !messages.length) {
			const look = await page.evaluate(() => {
				const busy = [...document.querySelectorAll("button")].find((one) => /Export PDF/.test(one.innerText));
				return busy?.getAttribute("aria-disabled") === "true" && busy.querySelector('[role="progressbar"]') ? "the Export PDF button shows a spinner" : "";
			});
			if (look && look !== seen) say(`      after ${((Date.now() - start) / 1000).toFixed(0)} s: ${look}`);
			seen = look || seen;
			await page.waitForTimeout(100);
			prints = await page.evaluate(() => globalThis.__prints ?? 0);
			messages = await messagesOf(page);
		}
		say(`      after ${((Date.now() - start) / 1000).toFixed(0)} s: the browser was asked to print ${prints} time(s); messages on the page: ${messages.length ? messages.join(" || ") : "none"}`);
		if (!prints) return;
		const frame = page.locator('iframe[title="Report PDF"]');
		const text = await frame.evaluate((element) => element.contentDocument.body.innerText);
		if (printPageText) {
			const [onFrame, onPage] = [linesOf(text), linesOf(printPageText)];
			const differing = [...onFrame.filter((line) => !onPage.includes(line)), ...onPage.filter((line) => !onFrame.includes(line))];
			say(`      lines that differ between what was given to the print dialog (${onFrame.length} lines) and the print page the PDF above was made from (${onPage.length} lines): ${differing.length ? differing.join(" / ") : "none"}`);
		} else {
			say(`      given to the print dialog: ${oneLine(text)}`);
		}
		await frame.evaluate((element) => element.contentWindow.dispatchEvent(new Event("afterprint")));
		await page.waitForTimeout(300);
	},

	"press in the message": async (page, { button }) => {
		await page.evaluate(() => {
			globalThis.__prints = 0;
		});
		await page.locator('.MuiSnackbar-root, [role="dialog"]').getByRole("button", { name: button }).last().click();
		await page.waitForTimeout(200);
	},

	"disturb": async (_page, { who = "Alex", ...fault }) => {
		if (fault.how) faults.set(who, fault);
		else faults.delete(who);
	},

	"start a new report": async (page, { path }) => {
		await goTo(page, path);
		await openWizard(page, path === "/reports" ? "Create reports" : "Create Report");
		await toTheSections(page);
	},

	"open Edit report": async (page) => {
		await page.getByRole("button", { name: "Edit report" }).click();
		await anArrow(page).waitFor();
	},

	"read the boxes": async (page) => {
		const { rows, others, says, alerts } = await readStep(page);
		for (const { name, numbers, says: message } of rows) {
			say(`      ${box(name.label, name).padEnd(24)} ${numbers.map((one) => box(one.label, one)).join("  ")}${message.length ? `   says: ${message.join(" / ")}` : ""}`);
		}
		for (const one of others) say(`      ${box(one.label, one)}`);
		say(`      error texts in the step: ${says.length ? says.join(" / ") : "none"}; ${await lastButton(page)}`);
		if (alerts.length) say(`      the dialog also says: ${alerts.map(oneLine).join(" / ")}`);
	},

	"click a box": async (page, { section, number, label }) => {
		const inside = number ? dialog(page).getByRole("group", { name: section, exact: true }) : dialog(page);
		await inside.getByRole("checkbox", { name: number ?? section ?? label, exact: true }).click();
		await page.waitForTimeout(150);
	},

	"type the name": async (page, { name }) => {
		await dialog(page).getByLabel("Name", { exact: true }).fill(name);
	},

	"move with the mouse": async (page, { section, way }) => {
		say(`    clicks "Move ${section} ${way}"`);
		await dialog(page).getByRole("button", { name: `Move ${section} ${way}`, exact: true }).click();
		await sayMoved(page);
	},

	"tab to": async (page, { name }) => {
		let times = 0;
		while (times < 80 && !(await focusOf(page)).endsWith(`"${name}"`)) {
			await page.keyboard.press("Tab");
			times++;
		}
		say(`    pressed the Tab key ${times} times; the keyboard is on ${await focusOf(page)}`);
	},

	"move with the key": async (page, { key }) => {
		say(`    pressed the ${key} key`);
		await page.keyboard.press(key);
		await sayMoved(page);
	},

	"open Edit report with the key": async (page, { key }) => {
		say(`    pressed the ${key} key`);
		await page.keyboard.press(key);
		await anArrow(page).waitFor();
	},

	"save with the key": async (page, { key, who = "Alex" }) => {
		say(`    pressed the ${key} key`);
		await page.keyboard.press(key);
		await settle(page);
		sayAnswer(who);
	},

	"press": async (page, { button, who = "Alex" }) => {
		await dialog(page).getByRole("button", { name: button }).last().click();
		await settle(page);
		if (button === "Cancel") return;
		if (await page.locator("[data-report-status]").count()) await reportShown(page);
		sayAnswer(who);
		say(`    the dialog is ${(await dialog(page).count()) ? "still open" : "closed"}`);
	},

	"go to the units": async (page) => {
		await next(page).click();
		await page.waitForTimeout(800);
	},

	"read the dialog": async (page) =>
		say(`    the dialog shows: ${oneLine(await dialog(page).last().innerText())}`),

	"pick reports": async (page, { names }) => {
		await goTo(page, "/reports");
		for (const name of names) {
			await page
				.getByRole("row")
				.filter({ has: page.getByRole("link", { name, exact: true }) })
				.getByRole("checkbox")
				.check();
		}
	},

	"read the row": async (_page, { report }) => {
		const database = new DatabaseSync(process.env.EXAMINE_DATABASE, { readOnly: true, timeout: 20000 });
		const row = database.prepare('SELECT "ShownMetricKeysJson" AS shown, "TemplatePayloadJson" AS payload FROM "Reports" WHERE "Id"=?').get(report);
		database.close();
		const { sections, notesInPdf } = JSON.parse(row.payload);
		say(`    stored in the database now: metrics shown ${row.shown}, sections ${JSON.stringify(sections.map(({ id, settings }) => [id, ...settings.numbers]))}, notes in the PDF ${JSON.stringify(notesInPdf ?? "(nothing is stored)")}`);
	},

	"load the page again": async (page) => {
		await page.reload();
		await reportShown(page);
	},
};

await run({
	steps: async () => {
		for (const [verb, more = {}] of details.steps) {
			if (verb === "say") {
				say(more.text);
				continue;
			}
			await VERBS[verb](await pageOf(more.who ?? "Alex"), more);
		}
	},
});
