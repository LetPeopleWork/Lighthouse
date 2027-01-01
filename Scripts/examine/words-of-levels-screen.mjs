// Opens places of a running Lighthouse in a real browser and prints, per place, the page, the place and the exact text.
// Started by words-of-levels-show.py with the scenario "places"; the details are places (names from PLACES below), the
// units per level, each person's API key, and for a disturbed run what happens to the address that answers the levels.
import { createRequire } from "node:module";
import { address, details, oneLine, open, run, say, settle } from "./report-screen.mjs";

const require = createRequire(`${process.env.EXAMINE_PAGES}/`);
const models = "./tests/models";
const { LighthousePage } = require(`${models}/app/LighthousePage.js`);
const { SettingsPage } = require(`${models}/settings/SettingsPage.js`);
const { DatabaseManagementPage } = require(`${models}/settings/DatabaseManagement/DatabaseManagementPage.js`);
const { ConnectionMappingPage } = require(`${models}/settings/Organization/ConnectionMappingPage.js`);
const { DeliveriesPage } = require(`${models}/portfolios/Deliveries/DeliveriesPage.js`);
const { DeliveryTimelineTab } = require(`${models}/portfolios/Deliveries/DeliveryTimelineTab.js`);
const { AllReportsPage } = require(`${models}/reports/AllReportsPage.js`);

const LEVELS = /\/api\/latest\/levels$/;
const MISSING = 987654;
const WORDS = /team|portfolio|strateg|goal|feature|work item|\bunit/i;

const pause = (ms) => new Promise((done) => setTimeout(done, ms));
const pathOf = (page) => new URL(page.url()).pathname;
const unitPath = (level, tab) => `/levels/${level}/units/${details.units[level][0].id}${tab ? `/${tab}` : ""}`;

/** The lines of an element that speak of a unit, an item or a limit, or all of them. */
const linesOf = async (locator, all = false) =>
	(await locator.innerText())
		.split("\n")
		.map((line) => line.trim())
		.filter((line) => line && (all || WORDS.test(line)));

const tell = (page, place, text) =>
	say(`  ${pathOf(page)} | ${place}: ${JSON.stringify(text)}`);

const notShown = (place, why) => say(`  ${place}: not shown: ${why}`);

const attempt = async (place, work) => {
	try {
		await work();
	} catch (failure) {
		notShown(place, oneLine(String(failure.message)).slice(0, 220));
	}
};

const started = [];
const pageOf = async (person = "Alex") => {
	const page = await open(details.people?.[person] ?? "");
	page.setDefaultTimeout(15000);
	if (details.disturb) await page.route(LEVELS, disturbed);
	started.push(page);
	return page;
};

const disturbed = async (route) => {
	if (details.disturb === "held back") {
		await pause(details.holdMs);
		await route.continue().catch(() => {});
	} else {
		await route.fulfill({ status: 500 });
	}
};

const visit = async (page, path) => {
	const from = Date.now();
	await page.goto(address + path);
	await page.locator("main").first().waitFor();
	await page.waitForFunction(() => {
		const main = document.querySelector("main");
		return main && main.innerText.trim().length > 20 && !main.querySelector('[role="progressbar"]');
	}, undefined, { timeout: 12000 }).catch(() => {});
	if (details.disturb) {
		say(`  ${path}: content shown after ${((Date.now() - from) / 1000).toFixed(1)} s`);
		await page.waitForTimeout(1200);
	} else {
		await settle(page);
	}
};

const mainLines = async (page, all) => linesOf(page.locator("main").first(), all);

const dialogLines = async (page) =>
	(await linesOf(page.getByRole("dialog").last(), true)).join(" / ");

const notThere = async () => {
	const page = await pageOf();
	for (const level of [3, 2, 1]) {
		await attempt(`a unit that is not there, level ${level}`, async () => {
			await visit(page, `/levels/${level}/units/${MISSING}`);
			tell(page, `a unit that is not there, level ${level}`, (await mainLines(page, true)).join(" / "));
		});
	}
};

const unitPage = async () => {
	const page = await pageOf();
	// A Team's first tab lists the items of the level above that the Team works on; its own items are on the other tabs.
	const tabs = { 3: [""], 2: [""], 1: ["", "forecasts", "metrics", "settings"] };
	for (const level of [3, 2, 1]) {
		for (const tab of tabs[level]) {
			await attempt(`page of a unit, level ${level}, tab ${tab || "first"}`, async () => {
				await visit(page, unitPath(level, tab));
				await page.waitForTimeout(2500);
				const open = await page.locator('[role="tab"][aria-selected="true"]').allInnerTexts();
				const lines = new Set(await mainLines(page));
				tell(page, `page of a unit, level ${level}, open tab ${JSON.stringify(open.map(oneLine))}, every line that names a unit or an item`, [...lines]);
			});
		}
	}
};

const delivery = async () => {
	for (const level of [3, 2]) {
		await attempt(`Delivery dialog, level ${level}`, async () => {
			const page = await pageOf();
			await visit(page, unitPath(level, "deliveries"));
			await new DeliveriesPage(page).addDelivery();
			await settle(page);
			tell(page, `Delivery dialog, level ${level}`, await dialogLines(page));
			for (const source of await page.getByRole("dialog").getByRole("button").allInnerTexts()) {
				if (/release/i.test(source)) say(`    the dialog offers the source ${JSON.stringify(source)}`);
			}
		});
		await attempt(`Delivery dialog when its items cannot be loaded, level ${level}`, async () => {
			const page = await pageOf();
			await visit(page, unitPath(level, "deliveries"));
			const refused = new Set();
			await page.route(/\/api\/latest\/(features|graphql)/i, (route) => {
				const what = `${route.request().url().replace(address, "")} ${route.request().postData() ?? ""}`;
				if (!/feature/i.test(what)) return route.fallback();
				refused.add(what.slice(0, 60));
				return route.fulfill({ status: 500 });
			});
			await new DeliveriesPage(page).addDelivery();
			await page.waitForTimeout(6000);
			tell(page, `Delivery dialog, its items refused (${[...refused].join("; ") || "no request was refused"})`, await dialogLines(page));
		});
	}
	notShown("Release tab text 'Work is tagged against this Release, ...'", "needs a connection to a tracker that offers Releases; the demo data is CSV files");
};

const timeline = async () => {
	for (const level of [3, 2]) {
		await attempt(`Delivery timeline, level ${level}`, async () => {
			const page = await pageOf();
			await visit(page, unitPath(level, "deliveries"));
			const deliveries = new DeliveriesPage(page);
			const name = `Examined delivery ${level}`;
			if (!(await page.getByRole("button", { name: new RegExp(name) }).count())) {
				const dialog = await deliveries.addDelivery();
				await dialog.setDeliveryName(name);
				await dialog.setDeliveryDate("2027-12-01");
				await settle(page);
				const boxes = page.getByRole("dialog").getByRole("checkbox");
				for (let at = 0; at < Math.min(await boxes.count(), 8); at++) await boxes.nth(at).check().catch(() => {});
				await dialog.save();
				await settle(page);
			}
			const item = deliveries.getDeliveryByName(name);
			await item.toggleDetails();
			const tab = new DeliveryTimelineTab(item);
			await tab.openTimelineTab();
			await settle(page);
			const shown = await linesOf(tab.tab, true);
			tell(page, `Delivery timeline, level ${level}`, shown.join(" / "));
			if (!shown.some((line) => /from outside/.test(line))) {
				notShown(`timeline lane 'A Team from outside this ...', level ${level}`, "no Team working on these items is outside the unit's own Teams in the demo data");
			}
		});
	}
};

const members = async () => {
	for (const level of [3, 2, 1]) {
		await attempt(`members, level ${level}`, async () => {
			const page = await pageOf();
			await page.route(/\/members(\?|$)/i, (route) => route.fulfill({ status: 500 }));
			await visit(page, unitPath(level, "access"));
			await page.waitForTimeout(1500);
			const alerts = await page.getByRole("alert").allInnerTexts();
			tell(page, `members that cannot be loaded, level ${level}`, alerts.map(oneLine));
		});
	}
};

const updateControls = async (page, place) => {
	const found = [];
	for (const button of await page.locator("main").getByRole("button", { name: /refresh|update/i }).all()) {
		const name = (await button.getAttribute("aria-label")) ?? oneLine(await button.innerText());
		const greyed = await button.isDisabled();
		await button.hover({ force: true }).catch(() => {});
		await page.waitForTimeout(600);
		const tips = (await page.getByRole("tooltip").allInnerTexts()).map(oneLine);
		await page.mouse.move(1, 1);
		await page.waitForTimeout(400);
		found.push(`button "${name}"${greyed ? " (greyed out)" : ""}${tips.length ? `, its tooltip "${tips.join(" / ")}"` : ""}`);
	}
	tell(page, place, found);
};

const limits = async () => {
	const page = await pageOf();
	for (const level of [3, 2, 1]) {
		await attempt(`update limit, level ${level}`, async () => {
			await visit(page, unitPath(level));
			await updateControls(page, `update limit, level ${level}, buttons`);
			tell(page, `update limit, level ${level}, texts about the limit`, (await mainLines(page, true)).filter((line) => /free|license|up to/i.test(line)));
		});
	}
};

const activity = async () => {
	const page = await pageOf();
	await visit(page, "/");
	const seen = new Set();
	await new LighthousePage(page).updateAllButton.click();
	const popover = await new LighthousePage(page).openTaskManager();
	for (let sample = 0; sample < 100; sample++) {
		for (const row of await popover.locator('[data-testid^="task-manager-row-"]').allInnerTexts()) {
			seen.add(oneLine(row).replace(/ — .*$/, ""));
		}
		await page.waitForTimeout(100);
	}
	tell(page, "Activity list after Update all, the name of every row seen in 10 s", [...seen].sort());
};

const moving = async () => {
	for (const person of ["Alex", "Sam"]) {
		await attempt(`why an item cannot be moved, ${person}`, async () => {
			const page = await pageOf(person);
			// Wide enough that the last column, which holds the row menu, is drawn.
			await page.setViewportSize({ width: 2560, height: 1440 });
			await visit(page, "/features");
			const menus = page.getByRole("button", { name: /^Move / });
			await menus.first().waitFor();
			// One example per sentence: the same words about another item add nothing.
			const refusals = new Map();
			const count = await menus.count();
			for (let at = 0; at < Math.min(count, 30); at++) {
				await menus.nth(at).click();
				const top = page.getByRole("menuitem", { name: "Move to Top" });
				const refusal = await top.getAttribute("title");
				if (refusal) refusals.set(refusal.replace(/^.*?(?=is also)/, ""), refusal);
				await page.keyboard.press("Escape");
				await page.getByRole("menu").waitFor({ state: "hidden" }).catch(() => {});
			}
			if (refusals.size) tell(page, `why an item cannot be moved, as ${person} reads it in the row menu`, [...refusals.values()]);
			else notShown(`why an item cannot be moved, ${person}`, `none of the ${Math.min(count, 30)} row menus opened refuses a move`);
		});
	}
};

const updateAll = async () => {
	const page = await pageOf();
	await attempt("Update all", async () => {
		await visit(page, "/");
		const button = new LighthousePage(page).updateAllButton;
		await button.hover({ force: true });
		await page.waitForTimeout(800);
		tell(page, "Update all, name of the button and its tooltip", {
			name: await button.getAttribute("aria-label"),
			greyed: await button.isDisabled(),
			tooltip: (await page.getByRole("tooltip").allInnerTexts()).map(oneLine),
		});
	});
};

const noAccess = async () => {
	const page = await pageOf("Sam");
	await attempt("overview without access", async () => {
		await visit(page, "/");
		tell(page, "overview for somebody with no access", (await mainLines(page, true)).join(" / "));
	});
};

const accessSettings = async () => {
	const page = await pageOf();
	await attempt("access settings", async () => {
		await visit(page, "/");
		const access = await new SettingsPage(page).goToRbacSettings();
		await settle(page);
		await page.waitForTimeout(1000);
		tell(page, "access settings, everything on the page", (await mainLines(page, true)).join(" / "));
		await access.openEveryoneSignedInQuestion();
		tell(page, "the question before everyone signed in can view everything", await dialogLines(page));
	});
};

const reports = async () => {
	const page = await pageOf("Sam");
	await attempt("reports for an Admin of nothing", async () => {
		await visit(page, "/reports");
		tell(page, "reports page for somebody who is Admin of nothing", (await mainLines(page, true)).slice(0, 12));
		const create = new AllReportsPage(page).createReportsButton;
		if (!(await create.count()) || (await create.isDisabled())) {
			if (await create.count()) {
				await create.hover({ force: true });
				await page.waitForTimeout(800);
				tell(page, "'Create reports' is greyed out, its tooltip", (await page.getByRole("tooltip").allInnerTexts()).map(oneLine));
			}
			notShown("owner step of Create reports", "this person cannot open 'Create reports'");
			return;
		}
		await create.click();
		await page.getByRole("dialog").waitFor();
		tell(page, "Create reports, first view", await dialogLines(page));
		const next = () => page.getByRole("dialog").getByRole("button", { name: "Next", exact: true });
		await page.getByRole("dialog").getByText(/Set today's flow/).first().click();
		for (let step = 0; step < 3 && (await next().count()); step++) {
			const name = page.getByRole("dialog").getByLabel("Name", { exact: true });
			if (await name.count()) await name.fill("Examined");
			if (await next().isDisabled()) break;
			await next().click();
			await settle(page);
		}
		tell(page, "Create reports, last step reached (who gets it)", await dialogLines(page));
	});
};

const onboarding = async () => {
	const page = await pageOf();
	await attempt("onboarding", async () => {
		await visit(page, "/");
		const stepper = page.getByTestId("onboarding-stepper");
		if (!(await stepper.count())) {
			notShown("onboarding steps", "the overview has none here");
			tell(page, "the overview instead", (await mainLines(page, true)).join(" / "));
			return;
		}
		tell(page, "onboarding steps on the overview", await linesOf(stepper, true));
		const third = stepper.locator(".MuiStepLabel-label", { hasText: /^Add Portfolio$/ });
		if (await third.count()) {
			await third.click();
			await page.waitForTimeout(700);
			tell(page, "onboarding, after choosing step 3", await linesOf(stepper, true));
		}
	});
};

const deleteAll = async () => {
	const page = await pageOf();
	await attempt("delete all data", async () => {
		await visit(page, "/");
		await new SettingsPage(page).goToDatabaseManagement();
		await settle(page);
		await new DatabaseManagementPage(page).openClearDialog();
		tell(page, "delete all data, the question", await dialogLines(page));
	});
};

const demoData = async () => {
	const page = await pageOf();
	await attempt("load demo data", async () => {
		await visit(page, "/");
		await new SettingsPage(page).goToDemoData();
		await settle(page);
		tell(page, "load demo data, the page's warning", (await mainLines(page, true)).filter((line) => /important|remove|delete/i.test(line)));
		await page.locator("main").getByRole("button", { name: /load|select/i }).first().click();
		tell(page, "load demo data, the question before it", await dialogLines(page));
	});
};

const question = async () => {
	const page = await pageOf();
	await attempt("question before an update", async () => {
		await visit(page, "/");
		await new SettingsPage(page).goToConnectionMapping();
		const mapping = new ConnectionMappingPage(page);
		await mapping.openConnection(details.connection);
		await mapping.waitUntilFieldsAndWriteBackAreShown();
		const from = Date.now();
		await mapping.saveNewField("Examined field", "examined.field");
		await page.getByRole("dialog").filter({ hasText: /^Update / }).waitFor();
		if (details.disturb) {
			say(`  question before an update: there ${((Date.now() - from) / 1000).toFixed(1)} s after Save on the new field`);
		}
		await page.waitForTimeout(700);
		tell(page, "question before an update, after adding an Additional Field", await dialogLines(page));
		const cancel = page.getByRole("dialog").getByRole("button", { name: "Cancel" });
		if (await cancel.count()) await cancel.click();
	});
};

const PLACES = {
	notThere, unitPage, delivery, timeline, members, limits, activity, moving,
	updateAll, noAccess, accessSettings, reports, onboarding, deleteAll, demoData, question,
};

await run({
	places: async () => {
		for (const place of details.places) {
			await attempt(place, PLACES[place]);
			for (const page of started.splice(0)) await page.context().close();
		}
	},
});
