// Works the connection pages of a running Lighthouse in a real browser, through the page objects of the E2E tests, and
// prints what a person sees there, the units that read such a connection and their refresh history included. Started by
// graphql-connections-show.py, card-repositories-show.py and card-folders-show.py, which also compile those page objects.
// Usage: node graphql-connections-screen.mjs <repository> <address> steps, with the compiled page objects in
// EXAMINE_PAGES and the steps, the person's key and the file for the captured texts as JSON in EXAMINE_DETAILS
import { appendFileSync, mkdirSync } from "node:fs";
import { createRequire } from "node:module";
import { folderSteps } from "./allowed-folders-steps.mjs";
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
const { RefreshHistoryPage } = require(
	`${models}/settings/SystemInfo/RefreshHistoryPage.js`,
);
const { LighthousePage } = require(`${models}/app/LighthousePage.js`);
const { AddTeamWizard } = require(`${models}/teams/AddTeamWizard.js`);
const { ConnectionMappingPage } = require(
	`${models}/settings/Organization/ConnectionMappingPage.js`,
);

const page = await open(details.person);
const list = new SystemConnectionsPage(page);
const edit = new WorkTrackingSystemEditPage(page);
const create = new WorkTrackingSystemCreateWizard(page);
// What the tracker calls the thing a unit picks, such as a board or a workflow.
const noun = details.noun ?? "Board";
const board = new BoardWizard(page, () => null, noun);
const newUnit = new AddTeamWizard(page);
const history = new RefreshHistoryPage(page);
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

/** Opens the form of a new connection and enters what is given: values by their label, and the folder of cards. */
const fillInNewConnection = async ({ type, method, values = [], folder }) => {
	await goTo(page, "/settings/system/connections/new");
	await create.selectWorkTrackingSystemType(type);
	await settle(page);
	if (method) await create.selectAuthenticationMethod(method);
	for (const [label, value] of values) {
		await create.setWorkTrackingSystemOption(label, value);
	}
	if (folder) {
		await create.folderFields.choose(folder.allowed);
		await create.folderFields.enterFolderInside(folder.inside ?? "");
	}
};

// The app's own way of adding a connection, stopping with what the page says wherever it does not go on.
const createThroughForm = async ({ type, method, values, folder, name }) => {
	await fillInNewConnection({ type, method, values, folder });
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
	await statesOnThePage();
};

const whatTheTrackersAre = async () => {
	await goTo(page, "/settings/system/connections/new");
	say(
		`  screen, the trackers offered for a new connection: ${JSON.stringify(await create.offeredTypes())}`,
	);
};

/** The fields of the form for each way to sign in that the tracker offers. */
const fieldsPerSignIn = async ({ type }) => {
	await whatTheTrackersAre();
	await create.selectWorkTrackingSystemType(type);
	await settle(page);
	const signIns = await create.offeredSignIns();
	say(`  screen, ways to sign in: ${JSON.stringify(signIns)}`);
	for (const signIn of signIns) {
		await create.selectAuthenticationMethod(signIn);
		await settle(page);
		await look(`the empty form with "${signIn}" chosen`);
	}
};

/** Presses "Next" on the filled-in form of a new connection, and prints only what the page then says. */
const checkNewConnection = async ({ what, type, method, values, folder }) => {
	await fillInNewConnection({ type, method, values, folder });
	await create.goToNextStep();
	await create.validatingButton
		.waitFor({ state: "hidden", timeout: 120000 })
		.catch(() => {});
	await settle(page);
	keep(await page.content());
	const alerts = await page.getByRole("alert").allInnerTexts();
	const goesOn = await create.connectionNameField.isVisible();
	say(
		`  screen, ${what}: ${goesOn ? "accepted, the form goes on to the name of the connection" : `the form stays and says ${JSON.stringify(alerts.map(oneLine))}`}`,
	);
};

/** The app's own way of adding a unit on the lowest level, with everything filled in by the picker. */
const createUnit = async ({ connection, tracker, choice, name }) => {
	await goTo(page, "/levels/1/units/new");
	await newUnit.selectWorkTrackingSystem(connection);
	await settle(page);
	await look("the form of a new unit, before anything is picked", true);
	await settings.selectWizard(tracker, noun);
	await settle(page);
	say(
		`  screen, ${noun.toLowerCase()}s offered: ${JSON.stringify(await board.offeredNames())}`,
	);
	await board.selectByName(choice);
	await settle(page);
	say(
		`  screen, the picker with ${choice} chosen: ${oneLine(await board.dialog.innerText())}`,
	);
	await board.confirm();
	await settle(page);
	await look("the form after Confirm", true);
	// A picker that fills in everything leads straight to the name.
	if (await newUnit.nextButton.isVisible()) {
		await statesOnThePage();
		await newUnit.goToNextStep();
		await settle(page);
	}
	await newUnit.setName(name);
	await newUnit.create(() => null);
	await settle(page);
	await look("after pressing Create");
};

const statesOnThePage = async () => {
	say(`    To Do states: ${JSON.stringify(await settings.getToDoStates())}`);
	say(`    Doing states: ${JSON.stringify(await settings.getDoingStates())}`);
	say(`    Done states: ${JSON.stringify(await settings.getDoneStates())}`);
};

/** What Refresh History says about one unit: the figures, and the cards that could not be read. */
const refreshHistory = async ({ unit }) => {
	await goTo(page, "/settings/system/refresh-history");
	await history.showUnit(unit);
	const text = await history.panel.innerText();
	keep(text);
	keep(await page.content());
	const figures = ["Total Runs", "Success Rate", "Last Run"];
	const shown = [];
	for (const caption of figures) {
		shown.push(oneLine(await history.figure(caption).innerText()));
	}
	say(`  screen, Refresh History of ${unit}: ${shown.join("; ")}`);
	const unreadable = await history.unreadableCards.allInnerTexts();
	say(
		`    about cards that could not be read: ${unreadable.length ? unreadable.join(" ") : "(nothing)"}`,
	);
	say(
		`    error messages on the page: ${JSON.stringify(await history.panel.getByRole("alert").allInnerTexts())}`,
	);
};

/** What the Activity panel in the app's bar says: the connections, what is running, the newest problems. */
const activity = async () => {
	await goTo(page, "/");
	const panel = await new LighthousePage(page).openTaskManager();
	await settle(page);
	const text = oneLine(await panel.innerText());
	keep(text);
	say(`  screen, the Activity panel: ${text.slice(0, 500)}`);
};

/** Opens the picker and reads it before the tracker has answered, and once more after that. */
const pickerWhileLoading = async ({ tracker }) => {
	const yesOrNo = (shown) => (shown ? "yes" : "no");
	const opened = Date.now();
	const seconds = () => ((Date.now() - opened) / 1000).toFixed(1);
	await settings.selectWizard(tracker, noun);
	await board.spinner.waitFor();
	await page.waitForTimeout(1000);
	const describe = async () => {
		say(`    every text in it: ${oneLine(await board.dialog.innerText())}`);
		say(
			`    a spinner: ${yesOrNo(await board.spinner.count())}; the field with the list: ${yesOrNo(await board.choice.count())}; Retry: ${yesOrNo(await board.retryButton.count())}; Confirm can be pressed: ${yesOrNo(await board.confirmButton.isEnabled())}`,
		);
	};
	say(`  screen, the picker ${seconds()} seconds after it was opened:`);
	await describe();
	mkdirSync(details.pictures, { recursive: true });
	const path = `${details.pictures}/picker-while-loading.png`;
	await page.screenshot({ path });
	say(`    a spinner, after the picture was taken: ${yesOrNo(await board.spinner.count())}`);
	say(`    picture: ${path}`);
	await board.spinner.waitFor({ state: "hidden", timeout: 90000 });
	say(`  screen, the picker after the answer came, ${seconds()} seconds after it was opened:`);
	await describe();
	say(`    it offers: ${JSON.stringify(await board.offeredNames())}`);
};

const steps = {
	...folderSteps({ page, list, create, edit }),
	activity,
	pickerWhileLoading,
	whatTheTrackersAre,
	fieldsPerSignIn,
	checkNewConnection,
	createUnit,
	refreshHistory,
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
		await settings.selectWizard(tracker, noun);
		await settle(page);
	},
	pickerText: async () => {
		const retry = (await board.retryButton.count()) > 0;
		say(
			`  screen, the picker: ${oneLine(await board.dialog.innerText())} (Retry offered: ${retry})`,
		);
		if (!retry) {
			say(`    it offers: ${JSON.stringify(await board.offeredNames())}`);
		}
	},
	offeredBoards: async () =>
		say(
			`  screen, ${noun.toLowerCase()}s offered: ${JSON.stringify(await board.offeredNames())}`,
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
		process.exitCode = 1;
		break;
	}
}
await browser.close();
