// Works the connection pages of a running Lighthouse in a real browser, through the page objects of the E2E tests, and
// prints what a person sees there. Started by graphql-connections-show.py, which also compiles those page objects.
// Usage: node graphql-connections-screen.mjs <repository> <address> steps, with the compiled page objects in
// EXAMINE_PAGES and the steps, the person's key and the file for the captured texts as JSON in EXAMINE_DETAILS
import { appendFileSync } from "node:fs";
import { createRequire } from "node:module";
import {
	browser,
	buttons,
	details,
	dialogText,
	goTo,
	oneLine,
	open,
	pageText,
	say,
	settle,
} from "./report-screen.mjs";

const require = createRequire(`${process.env.EXAMINE_PAGES}/`);
const models = "./tests/models";
const { SystemConnectionsPage } = require(
	`${models}/settings/WorkTrackingSystems/SystemConnectionsPage.js`,
);
const { WorkTrackingSystemCreateWizard } = require(
	`${models}/settings/WorkTrackingSystems/WorkTrackingSystemCreateWizard.js`,
);
const { WorkTrackingSystemEditPage } = require(
	`${models}/settings/WorkTrackingSystems/WorkTrackingSystemEditPage.js`,
);
const { BoardWizard } = require(`${models}/common/BoardWizard.js`);

const { BaseSettingsPage } = require(`${models}/common/BaseSettingsPage.js`);

const page = await open(details.person);
const list = new SystemConnectionsPage(page);
const edit = new WorkTrackingSystemEditPage(page);
const create = new WorkTrackingSystemCreateWizard(page);
const board = new BoardWizard(page, () => null, "Board");
const settings = new BaseSettingsPage(page, () => null);

const keep = (text) =>
	details.captured && appendFileSync(details.captured, `${text}\n`);
page.on("response", async (response) => {
	if (/\/api\//.test(response.url())) {
		keep(await response.text().catch(() => ""));
	}
});

const fieldsOnThePage = () =>
	page.evaluate(() =>
		[...document.querySelectorAll("input, textarea, [role=combobox]")]
			.filter((field) => field.checkVisibility())
			.map((field) => {
				const label =
					field.labels?.[0]?.innerText ??
					field.getAttribute("aria-label") ??
					"(no label)";
				const value = field.value ?? field.innerText;
				const help = field
					.closest(".MuiFormControl-root")
					?.querySelector(".MuiFormHelperText-root")?.innerText;
				return `${label.trim()}${field.type === "password" ? " [password]" : ""}=${JSON.stringify(value)}${help ? ` (${help})` : ""}`;
			}),
	);

const look = async (what) => {
	const text = await pageText(page);
	const fields = await fieldsOnThePage();
	keep(text);
	keep(await page.content());
	say(`  screen, ${what} (${new URL(page.url()).pathname}):`);
	say(`    text: ${text.slice(0, 1500)}`);
	if (fields.length > 0) say(`    fields: ${fields.join("; ")}`);
	say(
		`    spinners on the page: ${await page.getByRole("progressbar").count()}`,
	);
	say(`    buttons: ${(await buttons(page)).join(", ")}`);
	if (await page.getByRole("dialog").count()) {
		say(`    dialog: ${await dialogText(page)}`);
	}
};

const steps = {
	goto: async ({ path }) => goTo(page, path),
	look: async ({ what }) => look(what),
	rows: async () => {
		say("  screen, the rows of the list of connections:");
		for (const row of await list.rows.all()) {
			say(`    | ${oneLine(await row.innerText())} |`);
		}
	},
	edit: async ({ name }) => {
		await list.editConnection(name);
		await settle(page);
	},
	name: async ({ value }) => edit.setConnectionName(value),
	option: async ({ label, value }) =>
		edit.setWorkTrackingSystemOption(label, value),
	save: async () => {
		await edit.createButton.click();
		await settle(page);
	},
	type: async ({ tracker }) => {
		await create.selectWorkTrackingSystemType(tracker);
		await settle(page);
	},
	click: async ({ button }) => {
		await page.getByRole("button", { name: button, exact: true }).click();
		await settle(page);
	},
	delete: async ({ name }) => {
		await list.deleteConnection(name);
		await settle(page);
	},
	confirmDeletion: async () => {
		await list.confirmDeletion();
		await settle(page);
	},
	retry: async () => {
		await list.retryButton.first().click();
		await settle(page);
	},
	reload: async () => {
		await page.reload();
		await settle(page);
	},
	wait: async ({ seconds }) => page.waitForTimeout(seconds * 1000),
	offeredConnections: async () =>
		say(
			`  screen, connections offered: ${JSON.stringify(await settings.offeredConnections())}`,
		),
	chooseConnection: async ({ name }) => {
		await settings.chooseConnection(name);
		await settle(page);
	},
	openBoards: async ({ tracker }) => {
		await settings.selectWizard(tracker);
		await settle(page);
	},
	offeredBoards: async () =>
		say(
			`  screen, boards offered: ${JSON.stringify(await board.offeredNames())}`,
		),
	board: async ({ name }) => {
		await board.selectByName(name);
		await settle(page);
	},
	// Requests whose body holds the given word are answered as a broken server would, or are held back.
	disturb: async ({ word, how, seconds = 0 }) =>
		page.route(/\/api\//, async (route) => {
			const asked = `${route.request().url()} ${route.request().postData() ?? ""}`;
			if (!asked.includes(word)) return route.fallback();
			if (how === "fail") {
				return route.fulfill({ status: 500, body: "broken on purpose" });
			}
			await new Promise((done) => setTimeout(done, seconds * 1000));
			return route.fallback().catch(() => {});
		}),
	mend: async () => page.unroute(/\/api\//),
	// Does not wait for the answers, so that what stands on the screen while they are on their way can be read.
	gotoNow: async ({ path }) => {
		await page.goto(path);
		await page.waitForTimeout(1500);
	},
};

for (const [what, given = {}] of details.steps) {
	try {
		await steps[what](given);
	} catch (stopped) {
		say(
			`  screen: the step ${what} ${JSON.stringify(given)} could not be done: ${stopped.message.split("\n")[0]}`,
		);
		await look("where it stopped");
		break;
	}
}
await browser.close();
