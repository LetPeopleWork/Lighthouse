// Works with reports on a running Lighthouse in a real browser and prints what a person sees there.
// Started by report-work-show.py, which signs the browser in with an API key.
// Usage: node report-work-screen.mjs <repository> <address> <scenario>, with the key in the variable EXAMINE_KEY and the
// details of the scenario as JSON in EXAMINE_DETAILS
import { writeFileSync } from "node:fs";
import { createRequire } from "node:module";
import { DatabaseSync } from "node:sqlite";

const [repository, address, scenario] = process.argv.slice(2);
const require = createRequire(
	`${repository}/Lighthouse.EndToEndTests/package.json`,
);
const { chromium } = require("@playwright/test");
// A long run of one letter is written short, so that the rest of the line stays readable.
const say = (text) =>
	console.log(
		text.replace(
			/(.)\1{59,}/g,
			(run, letter) =>
				`${letter.repeat(10)}...(${run.length} times '${letter}')`,
		),
	);
const key = process.env.EXAMINE_KEY;
const details = JSON.parse(process.env.EXAMINE_DETAILS);
const PATIENCE = 30000;

const browser = await chromium.launch();

const open = async () => {
	const context = await browser.newContext({
		viewport: { width: 1920, height: 1080 },
		extraHTTPHeaders: key ? { "X-Api-Key": key } : {},
	});
	// The browser's print dialog cannot be read, so it is only counted.
	await context.addInitScript(() => {
		globalThis.print = () => {
			const top = globalThis.top ?? globalThis;
			top.__prints = (top.__prints ?? 0) + 1;
		};
	});
	const page = await context.newPage();
	// Otherwise a notice about a newer released version covers the page.
	await page.route(/\/version\/hasupdate$/i, (route) =>
		route.fulfill({ json: false }),
	);
	page.setDefaultTimeout(PATIENCE);
	return page;
};

/** A text on one line, its own lines separated by " / ". */
const oneLine = (text) =>
	text
		.split("\n")
		.map((line) => line.trim())
		.filter(Boolean)
		.join(" / ");

const settle = async (page) => {
	await page
		.waitForLoadState("networkidle", { timeout: 15000 })
		.catch(() => {});
	await page.waitForTimeout(700);
};

const goTo = async (page, path) => {
	await page.goto(address + path);
	await settle(page);
};

/** The page without the app's own bar and menu. */
const pageText = async (page) => {
	const main = page.locator("main");
	const from = (await main.count()) ? main.first() : page.locator("#root");
	return oneLine(await from.innerText());
};

const dialog = (page) => page.getByRole("dialog");

const dialogText = async (page) =>
	(await dialog(page).count())
		? oneLine(await dialog(page).last().innerText())
		: "(no dialog is open)";

const buttons = async (page, within = page.locator("body")) => {
	const names = [];
	for (const button of await within.getByRole("button").all()) {
		if (!(await button.isVisible())) continue;
		const name =
			(await button.getAttribute("aria-label")) ??
			oneLine(await button.innerText());
		if (name)
			names.push(`${name}${(await button.isDisabled()) ? " (greyed out)" : ""}`);
	}
	return names;
};

/** Sends a request as somebody else would, while this page stays as it is. */
const somebodyElse = async ({ what, key: theirs, method, path, body }) => {
	if (method === "SQL") {
		const database = new DatabaseSync(process.env.EXAMINE_DATABASE, {
			timeout: 20000,
		});
		database.exec(path);
		database.close();
		say(`    ${what}, directly in the database: ${path}`);
		return;
	}
	const answer = await fetch(address + path, {
		method,
		headers: { "X-Api-Key": theirs, "Content-Type": "application/json" },
		body: body && JSON.stringify(body),
	});
	const text = await answer.text();
	say(
		`    ${what}: ${method} ${path} -> status ${answer.status}, ${text.slice(0, 300) || "(empty)"}`,
	);
};

/** What the server answered to the changes this page sends. */
const reportAnswers = (page) =>
	page.on("response", async (answer) => {
		const sent = answer.request().postData() ?? "";
		if (/mutation \w+/.test(sent)) {
			say(
				`    the page sent ${sent.match(/mutation (\w+)/)[1]} and received status ${answer.status()}: ${(await answer.text()).slice(0, 1500)}`,
			);
		}
	});

const openWizard = async (page, buttonName) => {
	await page.getByRole("button", { name: buttonName }).click();
	await dialog(page)
		.getByText(/Set today's flow against a window that stays as it was\./)
		.waitFor();
};
const next = (page) =>
	dialog(page).getByRole("button", { name: "Next", exact: true });

/** From an open wizard on its first step through the dates and the name. Stops where Next is greyed out. */
const fillWizard = async (page, { thenEndsOn, thenDays, name }) => {
	await next(page).click();
	await dialog(page)
		.getByLabel("Then ends on")
		.waitFor();
	if (thenEndsOn)
		await dialog(page).getByLabel("Then ends on").fill(thenEndsOn);
	if (thenDays !== undefined) {
		await dialog(page)
			.getByLabel("Then length in days")
			.fill(String(thenDays));
	}
	await page.waitForTimeout(500);
	say(`    step with the dates: ${await dialogText(page)}`);
	if (await next(page).isDisabled()) {
		say(`    buttons: ${JSON.stringify(await buttons(page, dialog(page)))}`);
		return false;
	}
	await next(page).click();
	const field = dialog(page).getByLabel("Name", { exact: true });
	await field.fill(name);
	await page.waitForTimeout(300);
	const held = (await field.inputValue()).length;
	if (held !== name.length) {
		say(`    a name of ${name.length} characters was put into the Name field, which holds ${held} of them`);
	}
	return true;
};

const press = async (page, name) => {
	const button = dialog(page).getByRole("button", { name, exact: true });
	if (await button.isDisabled()) {
		say(`    "${name}" is greyed out and cannot be pressed`);
		return false;
	}
	await button.click();
	await settle(page);
	return true;
};

const notes = (page) => page.getByTestId("report-notes");

const openNotes = async (page) => {
	await page.getByTestId("report-notes-toggle").click();
	await page.waitForTimeout(600);
};

const showNotes = async (page, what) => {
	await page.waitForTimeout(400);
	say(`    ${what}: ${oneLine(await notes(page).innerText())}`);
};

const note = (page, text) =>
	notes(page).getByTestId("report-note").filter({ hasText: text });

// Which of the page's requests carry which part, for the pages of either version.
const PARTS = {
	report: {
		rest: /\/reports\/\d+$/,
		graphql: /query Report\s*\(/,
		box: '[data-testid="report-view"], main',
	},
	notes: {
		rest: /\/reports\/\d+\/notes$/,
		graphql: /query ReportNotes\b/,
		box: '[data-testid="report-notes"]',
	},
	all: {
		rest: /\/api\/latest\/reports$/,
		graphql: /query AllReports\b/,
		box: '[data-testid="all-reports"]',
	},
};

const isFor = (part, request) =>
	request.url().endsWith("/api/graphql")
		? part.graphql.test(request.postData() ?? "")
		: request.method() === "GET" && part.rest.test(request.url());

const anError = { message: "Unexpected Execution Error", path: ["unit"] };
const DISTURBANCES = [
	{
		what: "The answer is held back for 5 seconds",
		answer: async (route) => {
			await new Promise((done) => setTimeout(done, 5000));
			await route.continue().catch(() => {});
		},
	},
	{
		what: "The server answers 500",
		answer: (route) => route.fulfill({ status: 500 }),
	},
	{
		what: "The connection breaks",
		answer: (route) => route.abort("connectionreset"),
	},
	{
		what: "The server answers 200 with an error in it and no data",
		onlyGraphQl: true,
		answer: (route) =>
			route.fulfill({
				json: { errors: [anError], data: { unit: null, reports: null } },
			}),
	},
];

const lookAt = (page, box) =>
	page.evaluate((selector) => {
		const found =
			document.querySelector(selector.split(", ")[0]) ??
			document.querySelector("main") ??
			document.body;
		const visible = (element) => element.checkVisibility();
		const body = found.querySelector('[data-testid^="widget-shell-body"]');
		const spinners = [...found.querySelectorAll('[role="progressbar"]')];
		return {
			text: found.innerText.trim().replace(/\s*\n\s*/g, " / ").slice(0, 420),
			spinners: spinners.filter(visible).length,
			dimmed: body ? Number(getComputedStyle(body).opacity) < 1 : false,
			retry: [...document.querySelectorAll("button")].some(
				(button) => visible(button) && /retry/i.test(button.innerText),
			),
		};
	}, box);

/** Prints the look each time it changes, with the seconds since the start, until nothing changed for a while. */
const watch = async (page, box, asked, quiet = 10000) => {
	const start = Date.now();
	let last;
	let changedAt = start;
	let count = -1;
	while (Date.now() - changedAt < quiet && Date.now() - start < 40000) {
		const look = await lookAt(page, box).catch(() => undefined);
		const text = JSON.stringify(look);
		if (look && (text !== last || asked.count !== count)) {
			const seconds = ((Date.now() - start) / 1000).toFixed(1);
			say(
				`      after ${seconds} s: requests sent ${asked.count}, spinners ${look.spinners}, dimmed ${look.dimmed}, Retry offered ${look.retry}; shows: ${look.text || "(nothing)"}`,
			);
			last = text;
			count = asked.count;
			changedAt = Date.now();
		}
		await page.waitForTimeout(150);
	}
	say(`      requests sent in all: ${asked.count}`);
};

/** The report is read, or nothing more is coming. */
const reportShown = async (page) => {
	await page
		.locator('[data-report-status="ready"]')
		.waitFor({ timeout: 10000 })
		.catch(() => {});
	await settle(page);
};

const scenarios = {
	report: async () => {
		const page = await open();
		const seen = {};
		for (const { label, path } of details.reports) {
			await goTo(page, path);
			await reportShown(page);
			const onScreen = await page.locator("main").first().innerText();
			let onPaper = "(the page offers no Export PDF)";
			const exportButton = page.getByRole("button", { name: "Export PDF" });
			if (await exportButton.count()) {
				await page.evaluate(() => {
					globalThis.__prints = 0;
				});
				await exportButton.click();
				await page.waitForFunction(() => globalThis.__prints > 0);
				const frame = page.locator('iframe[title="Report PDF"]');
				onPaper = await frame.evaluate(
					(element) => element.contentDocument.body.innerText,
				);
				await frame.evaluate((element) =>
					element.contentWindow.dispatchEvent(new Event("afterprint")),
				);
			}
			seen[label] = { page: onScreen, pdf: onPaper };
		}
		writeFileSync(details.out, JSON.stringify(seen));
	},

	look: async () => {
		const page = await open();
		const asked = { count: 0 };
		page.on("request", (request) => {
			if (request.url().endsWith("/api/graphql")) asked.count++;
		});
		for (const { label, path } of details.pages) {
			asked.count = 0;
			await goTo(page, path);
			await page.waitForTimeout(details.wait ?? 500);
			say(`  ${label} (${path})`);
			say(`    shows: ${await pageText(page)}`);
			say(`    buttons: ${JSON.stringify(await buttons(page, page.locator("main, #root").first()))}`);
			say(`    GraphQL requests sent by this page load: ${asked.count}`);
		}
	},

	"right-removed": async () => {
		const page = await open();
		await goTo(page, details.path);
		await somebodyElse(details.meanwhile);
		page.on("response", async (answer) => {
			const sent = answer.request().postData() ?? "";
			if (/query Report\s*\(/.test(sent)) {
				say(`    the page received: status ${answer.status()}, ${await answer.text()}`);
			}
		});
		await page.getByRole("link", { name: details.report, exact: true }).click();
		await page.waitForTimeout(8000);
		say(`    8 seconds after clicking "${details.report}" the page shows: ${await pageText(page)}`);
		say(`    buttons: ${JSON.stringify(await buttons(page, page.locator("main, #root").first()))}`);
	},

	"owners-step": async () => {
		const page = await open();
		await goTo(page, "/reports");
		const create = page.getByRole("button", { name: "Create reports" });
		if (!(await create.count()) || (await create.isDisabled())) {
			say(
				`    "Create reports" is ${(await create.count()) ? "greyed out" : "not on the page"}`,
			);
			return;
		}
		await openWizard(page, "Create reports");
		await next(page).click();
		await dialog(page).getByLabel("Then ends on").waitFor();
		await next(page).click();
		await dialog(page).getByLabel("Name", { exact: true }).fill("A name");
		await next(page).click();
		await page.waitForTimeout(800);
		say(`    the wizard's step "Who gets this report?": ${await dialogText(page)}`);
	},

	"create-report": async () => {
		const page = await open();
		reportAnswers(page);
		await goTo(page, details.path);
		const create = page.getByRole("button", { name: "Create Report" });
		if (!(await create.count()) || (await create.isDisabled())) {
			say(`    page: ${await pageText(page)}`);
			say(`    buttons: ${JSON.stringify(await buttons(page, page.locator("main, #root").first()))}`);
			return;
		}
		await openWizard(page, "Create Report");
		if (!(await fillWizard(page, details))) return;
		if (details.meanwhile) await somebodyElse(details.meanwhile);
		if (!(await press(page, "Create"))) {
			say(`    dialog: ${await dialogText(page)}`);
			return;
		}
		await reportShown(page);
		say(`    after "Create" the address is ${new URL(page.url()).pathname}`);
		say(
			`    ${(await dialog(page).count()) ? `dialog: ${await dialogText(page)}` : `page: ${(await pageText(page)).slice(0, 400)}`}`,
		);
	},

	"two-edits": async () => {
		const page = await open();
		reportAnswers(page);
		await goTo(page, details.path);
		await reportShown(page);
		await page.getByRole("button", { name: "Edit report" }).click();
		await dialog(page).waitFor();
		while ((await next(page).count()) && !(await next(page).isDisabled())) {
			await next(page).click();
			await page.waitForTimeout(300);
		}
		const name = dialog(page).getByLabel("Name", { exact: true });
		await name.fill(details.name);
		say(`    the second person has typed the name "${details.name}" and not saved yet`);
		await somebodyElse(details.meanwhile);
		for (const attempt of ["first", "second"]) {
			say(`  The second person presses Save, ${attempt} time`);
			if (!(await press(page, "Save"))) break;
			say(`    dialog: ${await dialogText(page)}`);
			if (!(await name.count())) break;
			say(`    the Name field still holds: "${await name.inputValue()}"`);
		}
		if (await dialog(page).count()) {
			await dialog(page).getByRole("button", { name: "Cancel" }).click();
			say(`  After Cancel the page shows: ${(await pageText(page)).slice(0, 300)}`);
			await page.reload();
			await reportShown(page);
			say(`  After loading the page again it shows: ${(await pageText(page)).slice(0, 300)}`);
		}
	},

	notes: async () => {
		const page = await open();
		reportAnswers(page);
		await goTo(page, details.path);
		await reportShown(page);
		await openNotes(page);
		await showNotes(page, "the notes as opened");
		const input = page.getByTestId("report-note-input");
		if (!(await input.count())) {
			say("    there is no field to write a note in");
			say(`    buttons among the notes: ${JSON.stringify(await buttons(page, notes(page)))}`);
			return;
		}
		const add = async (text, label) => {
			say(`  Adding ${label}`);
			await input.fill(text);
			await page.getByTestId("save-report-note-button").click();
			await settle(page);
			await showNotes(page, "the notes then");
		};
		await add("", "an empty note");
		await add("x".repeat(2001), "a note of 2001 characters");
		await add("Written on the page", "a note");
		say("  Changing that note with Edit, to an empty text and then to a new one");
		await note(page, "Written on the page")
			.getByRole("button", { name: "Edit" })
			.click();
		const text = page.getByRole("textbox", { name: "Note text" });
		for (const changed of ["", "y".repeat(2001), "Changed on the page"]) {
			await text.fill(changed);
			await notes(page).getByRole("button", { name: "Save" }).click();
			await settle(page);
			await showNotes(
				page,
				`after Save with ${changed.length} characters`,
			);
		}
		say("  Deleting that note with Delete");
		await note(page, "Changed on the page")
			.getByRole("button", { name: "Delete" })
			.click();
		await settle(page);
		await showNotes(page, "the notes then");
		for (const gone of details.gone) {
			say(
				`  "${gone.text}" is deleted by somebody else while the page is open, then ${gone.press} is pressed on it`,
			);
			await somebodyElse(gone.meanwhile);
			await note(page, gone.text)
				.getByRole("button", { name: gone.press })
				.click();
			if (gone.press === "Edit") {
				await text.fill("Too late");
				await notes(page).getByRole("button", { name: "Save" }).click();
			}
			await settle(page);
			await showNotes(page, "the notes then");
			const cancel = notes(page).getByRole("button", { name: "Cancel" });
			if (await cancel.count()) await cancel.click();
		}
		await page.reload();
		await reportShown(page);
		await openNotes(page);
		await showNotes(page, "after loading the page again");
	},

	"bulk-create": async () => {
		const page = await open();
		reportAnswers(page);
		await goTo(page, "/reports");
		const create = page.getByRole("button", { name: "Create reports" });
		if (await create.isDisabled()) {
			say(`    "Create reports" is greyed out`);
			await create.hover({ force: true });
			await page.waitForTimeout(800);
			const tooltip = page.getByRole("tooltip");
			if (await tooltip.count())
				say(`    on hovering it: ${oneLine(await tooltip.innerText())}`);
			return;
		}
		await openWizard(page, "Create reports");
		await next(page).click();
		await dialog(page).getByLabel("Then ends on").waitFor();
		await next(page).click();
		await dialog(page).getByLabel("Name", { exact: true }).fill(details.name);
		await next(page).click();
		await page.waitForTimeout(800);
		for (const unit of details.units) {
			await dialog(page).getByRole("checkbox", { name: unit, exact: true }).check();
		}
		if (details.selectAll) {
			for (const button of await dialog(page)
				.getByRole("button", { name: /^Select all/ })
				.all()) {
				if (!(await button.isDisabled())) await button.click();
			}
		}
		const createButton = dialog(page).getByRole("button", {
			name: /^Create \d+ reports?$|^Create reports$|^Create$/,
		});
		say(
			`    units ticked: ${await dialog(page).getByRole("checkbox", { checked: true }).count()}; buttons: ${JSON.stringify((await buttons(page, dialog(page))).filter((name) => !name.startsWith("Open ")))}`,
		);
		const limit = dialog(page).getByText(/Pick at most/);
		if (await limit.count()) say(`    the wizard says: ${await limit.first().innerText()}`);
		if (details.lookOnly) return;
		if (details.meanwhile) await somebodyElse(details.meanwhile);
		await createButton.click();
		await settle(page);
		say(`    the result: ${await dialogText(page)}`);
	},

	"bulk-remove": async () => {
		const page = await open();
		reportAnswers(page);
		await goTo(page, "/reports");
		for (const name of details.pick) {
			await page
				.getByRole("row")
				.filter({ has: page.getByRole("link", { name, exact: true }) })
				.getByRole("checkbox")
				.check();
		}
		await page
			.getByRole("button", { name: `Remove (${details.pick.length})` })
			.click();
		say(`    asked to confirm: ${await dialogText(page)}`);
		for (const request of details.meanwhile) await somebodyElse(request);
		await dialog(page)
			.getByRole("button", { name: /^Remove \d+/ })
			.click();
		await settle(page);
		say(`    the result: ${await dialogText(page)}`);
		const done = dialog(page).getByRole("button", { name: "Done" });
		if (await done.count()) await done.click();
		await settle(page);
		say(`    the page then: ${await pageText(page)}`);
	},

	disturb: async () => {
		const part = PARTS[details.part];
		const isNotes = details.part === "notes";
		const first = await open();
		let usesGraphQl = false;
		first.on("request", (request) => {
			usesGraphQl ||=
				request.url().endsWith("/api/graphql") && isFor(part, request);
		});
		await goTo(first, details.path);
		if (isNotes) await openNotes(first);
		await first.waitForTimeout(500);
		say(
			`  These pages ask for it over ${usesGraphQl ? "GraphQL" : "REST"}. Undisturbed it shows: ${(await lookAt(first, part.box)).text}`,
		);
		await first.context().close();

		for (const { what, answer, onlyGraphQl } of DISTURBANCES) {
			if (onlyGraphQl && !usesGraphQl) {
				say(`\n  == ${what}: not possible here, REST answers with a status`);
				continue;
			}
			say(`\n  == ${what}`);
			const page = await open();
			const asked = { count: 0 };
			await page.route("**/api/**", (route) => {
				if (!isFor(part, route.request())) return route.fallback();
				asked.count++;
				return answer(route);
			});
			await page.goto(address + details.path);
			if (isNotes) await openNotes(page);
			await watch(page, part.box, asked);
			await page.context().close();
		}
	},

	"moved-on": async () => {
		const { held, other } = details;
		const page = await open();
		await page.route("**/api/**", async (route) => {
			const sent = route.request().postData() ?? "";
			const forHeld =
				route.request().url().endsWith(`/reports/${held.id}`) ||
				(/query Report\s*\(/.test(sent) &&
					JSON.parse(sent).variables.id === held.id);
			if (forHeld) {
				await new Promise((done) => setTimeout(done, 8000));
				say(`    (the held back answer for "${held.name}" is let through now)`);
				await route.continue().catch(() => {});
				return;
			}
			await route.fallback();
		});
		await page.goto(address + held.path);
		await page.waitForTimeout(1500);
		say(`    opened "${held.name}", its answer held back; the page shows: ${(await pageText(page)).slice(0, 200)}`);
		await page.evaluate((path) => {
			history.pushState({}, "", path);
			dispatchEvent(new PopStateEvent("popstate"));
		}, other.path);
		await reportShown(page);
		say(`    the reader moved on to "${other.name}"; the page shows: ${(await pageText(page)).slice(0, 300)}`);
		await page.waitForTimeout(10000);
		say(`    10 seconds later the page shows: ${(await pageText(page)).slice(0, 300)}`);
		say(`    address: ${new URL(page.url()).pathname}`);
	},
};

try {
	await scenarios[scenario]();
} finally {
	await browser.close();
}
