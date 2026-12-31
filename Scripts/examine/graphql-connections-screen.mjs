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
const { ConnectionMappingPage } = require(
	`${models}/settings/Organization/ConnectionMappingPage.js`,
);

const page = await open(details.person);
const list = new SystemConnectionsPage(page);
const edit = new WorkTrackingSystemEditPage(page);
const create = new WorkTrackingSystemCreateWizard(page);
const board = new BoardWizard(page, () => null, "Board");
const settings = new BaseSettingsPage(page, () => null);
const mapping = new ConnectionMappingPage(page);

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
				const typed = field.value ?? field.innerText;
				const value =
					field.type === "password" && typed ? "(filled in)" : typed;
				const help = field
					.closest(".MuiFormControl-root")
					?.querySelector(".MuiFormHelperText-root")?.innerText;
				return `${label.trim()}${field.type === "password" ? " [password]" : ""}=${JSON.stringify(value)}${help ? ` (${help})` : ""}`;
			}),
	);

const look = async (what, whole = false) => {
	const text = await pageText(page);
	const fields = await fieldsOnThePage();
	keep(text);
	keep(await page.content());
	say(`  screen, ${what} (${new URL(page.url()).pathname}):`);
	say(`    text: ${whole ? text : text.slice(0, 1500)}`);
	if (fields.length > 0) say(`    fields: ${fields.join("; ")}`);
	say(
		`    spinners on the page: ${await page.getByRole("progressbar").count()}`,
	);
	say(`    buttons: ${(await buttons(page)).join(", ")}`);
	if (await page.getByRole("dialog").count()) {
		say(`    dialog: ${await dialogText(page)}`);
	}
};

/** Everything written anywhere on the page, the app's own bar, open choices and dialogs included. */
const everything = async (what) => {
	const text = oneLine(await page.locator("body").innerText());
	keep(text);
	keep(await page.content());
	say(
		`  screen, ${what} (${new URL(page.url()).pathname}), every visible text:`,
	);
	say(`    ${text}`);
	const fields = await fieldsOnThePage();
	if (fields.length > 0) say(`    fields: ${fields.join("; ")}`);
};

const rows = async () => {
	say("  screen, the rows of the list of connections:");
	for (const row of await list.rows.all()) {
		say(`    | ${oneLine(await row.innerText())} |`);
	}
};

// The app's own way of adding a connection, stopping with what the page says wherever it does not go on.
const createThroughForm = async ({ type, method, values, name }) => {
	await goTo(page, "/settings/system/connections/new");
	await create.selectWorkTrackingSystemType(type);
	await settle(page);
	if (method) await create.selectAuthenticationMethod(method);
	for (const [label, value] of values) {
		await create.setWorkTrackingSystemOption(label, value);
	}
	await look("the form filled in", true);
	if (await create.nextButton.isDisabled()) {
		say('    "Next" is greyed out and cannot be pressed');
		return;
	}
	await create.goToNextStep();
	await create.validatingButton
		.waitFor({ state: "hidden", timeout: 120000 })
		.catch(() => {});
	await settle(page);
	await look('after pressing "Next", which checks what was entered', true);
	if (await create.itemTypesHeading.isVisible()) {
		await create.acceptTheProposedItemTypes();
		await settle(page);
	}
	if (!(await create.connectionNameField.isVisible())) return;
	await create.setConnectionName(name);
	await create.pressCreate();
	await settle(page);
	await look('after pressing "Create"');
	await goTo(page, "/settings/system/connections");
	await rows();
	await list.editConnection(name);
	await settle(page);
	await page.reload();
	await settle(page);
	await look(`the edit form of ${name} after a reload`, true);
};

const unitSettings = async () => {
	say("  screen, the settings of the unit:");
	say(
		`    ticked work item types: ${JSON.stringify(await settings.getWorkItemTypes())}`,
	);
	say(`    To Do states: ${JSON.stringify(await settings.getToDoStates())}`);
	say(`    Doing states: ${JSON.stringify(await settings.getDoingStates())}`);
	say(`    Done states: ${JSON.stringify(await settings.getDoneStates())}`);
};

const steps = {
	createThroughForm,
	everything: async ({ what }) => everything(what),
	unitSettings,
	openConnectionChoice: async () => settings.openConnectionChoice(),
	confirmBoard: async () => {
		// The settings save themselves; what the page sends and receives then tells why something was not stored.
		page.on("response", async (answer) => {
			const request = answer.request();
			if (request.method() === "GET" || !/\/api\//.test(request.url())) return;
			const body = await answer.text().catch(() => "");
			say(
				`    the page sent ${request.method()} ${new URL(request.url()).pathname} and received status ${answer.status()}: ${body.slice(0, 600) || "(empty)"}`,
			);
		});
		await board.confirm();
		await settle(page);
	},
	mappingOf: async ({ name }) => {
		await mapping.openConnection(name);
		await mapping.waitUntilFieldsAndWriteBackAreShown();
	},
	saveNewField: async ({ name, reference }) => {
		await mapping.saveNewField(name, reference);
		await settle(page);
	},
	goto: async ({ path }) => goTo(page, path),
	look: async ({ what, whole }) => look(what, whole),
	rows,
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
	query: async ({ label, value }) => {
		await settings.setDataRetrievalValue(value, label);
		await page.keyboard.press("Tab");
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
