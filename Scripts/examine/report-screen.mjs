// What the browser halves of the examine commands about reports share: the browser, signed in with an API key, and what a
// person does and reads on the report pages.
// Such a script is started with <repository> <address> <scenario>, the key in the variable EXAMINE_KEY and the details of
// the scenario as JSON in EXAMINE_DETAILS.
import { createRequire } from "node:module";
import { DatabaseSync } from "node:sqlite";

export const [repository, address, scenario] = process.argv.slice(2);
const require = createRequire(
	`${repository}/Lighthouse.EndToEndTests/package.json`,
);
const { chromium } = require("@playwright/test");
// A long run of one letter is written short, so that the rest of the line stays readable.
export const say = (text) =>
	console.log(
		text.replace(
			/(.)\1{59,}/g,
			(run, letter) =>
				`${letter.repeat(10)}...(${run.length} times '${letter}')`,
		),
	);
const key = process.env.EXAMINE_KEY;
export const details = JSON.parse(process.env.EXAMINE_DETAILS);
const PATIENCE = 30000;

export const browser = await chromium.launch();

/** A page of its own, signed in with the key given, which is the script's own unless another person opens it. */
export const open = async (as = key) => {
	const context = await browser.newContext({
		baseURL: address,
		viewport: { width: 1920, height: 1080 },
		extraHTTPHeaders: as ? { "X-Api-Key": as } : {},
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
export const oneLine = (text) =>
	text
		.split("\n")
		.map((line) => line.trim())
		.filter(Boolean)
		.join(" / ");

export const settle = async (page) => {
	await page
		.waitForLoadState("networkidle", { timeout: 15000 })
		.catch(() => {});
	await page.waitForTimeout(700);
};

export const goTo = async (page, path) => {
	await page.goto(address + path);
	await settle(page);
};

/** The page without the app's own bar and menu. */
export const pageText = async (page) => {
	const main = page.locator("main");
	const from = (await main.count()) ? main.first() : page.locator("#root");
	return oneLine(await from.innerText());
};

export const dialog = (page) => page.getByRole("dialog");

export const dialogText = async (page) =>
	(await dialog(page).count())
		? oneLine(await dialog(page).last().innerText())
		: "(no dialog is open)";

export const buttons = async (page, within = page.locator("body")) => {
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
export const somebodyElse = async ({ what, key: theirs, method, path, body }) => {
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
export const reportAnswers = (page) =>
	page.on("response", async (answer) => {
		const sent = answer.request().postData() ?? "";
		if (/mutation \w+/.test(sent)) {
			say(
				`    the page sent ${sent.match(/mutation (\w+)/)[1]} and received status ${answer.status()}: ${(await answer.text()).slice(0, 1500)}`,
			);
		}
	});

export const openWizard = async (page, buttonName) => {
	await page.getByRole("button", { name: buttonName }).click();
	await dialog(page)
		.getByText(/Set today's flow against a window that stays as it was\./)
		.waitFor();
};
export const next = (page) =>
	dialog(page).getByRole("button", { name: "Next", exact: true });

export const press = async (page, name) => {
	const button = dialog(page).getByRole("button", { name, exact: true });
	if (await button.isDisabled()) {
		say(`    "${name}" is greyed out and cannot be pressed`);
		return false;
	}
	await button.click();
	await settle(page);
	return true;
};

/** The report is read, or nothing more is coming. */
export const reportShown = async (page) => {
	await page
		.locator('[data-report-status="ready"]')
		.waitFor({ timeout: 10000 })
		.catch(() => {});
	await settle(page);
};

/** Runs the scenario this script was started with, and closes the browser whatever happens. */
export const run = async (scenarios) => {
	try {
		await scenarios[scenario]();
	} finally {
		await browser.close();
	}
};
