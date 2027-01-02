// Works the pages on which the organisation's set-up is read and changed, through the page objects of the E2E tests, and
// prints what a person sees there. Started by organisation-set-up-show.py, which also compiles those page objects.
// Usage: node organisation-set-up-screen.mjs <repository> <address> steps, with the compiled page objects in
// EXAMINE_PAGES and the steps and the person's key as JSON in EXAMINE_DETAILS
import { createRequire } from "node:module";
import {
	browser,
	buttons,
	details,
	dialogText,
	goTo,
	oneLine,
	open,
	say,
	settle,
	somebodyElse,
} from "./report-screen.mjs";

const require = createRequire(`${process.env.EXAMINE_PAGES}/`);
const models = "./tests/models";
const organisation = `${models}/settings/Organization`;
const { StructureAndTermsPage } = require(
	`${organisation}/StructureAndTermsPage.js`,
);
const { CalendarPage } = require(`${organisation}/CalendarPage.js`);
const { RefreshAndOrderingPage } = require(
	`${organisation}/RefreshAndOrderingPage.js`,
);
const {
	ConnectionMappingPage,
	RemoveItemTypeDialog,
	CopyMappingDialog,
} = require(`${organisation}/ConnectionMappingPage.js`);
const { MetricsPage } = require(`${models}/metrics/MetricsPage.js`);
const { LighthousePage } = require(`${models}/app/LighthousePage.js`);

const page = await open(details.person);
const terms = new StructureAndTermsPage(page);
const calendar = new CalendarPage(page);
const refresh = new RefreshAndOrderingPage(page);
const mapping = new ConnectionMappingPage(page);
const removal = new RemoveItemTypeDialog(page);
const app = new LighthousePage(page);

// What the page sends to change something, and what it is told.
page.on("response", async (answer) => {
	const sent = answer.request().postData() ?? "";
	const change = sent.match(/mutation (\w+)/);
	if (change) {
		say(
			`    the page sent ${change[1]} and received status ${answer.status()}: ${(await answer.text().catch(() => "")).slice(0, 900)}`,
		);
	}
});

const fields = () =>
	page.evaluate(() =>
		[...document.querySelectorAll("main input, [role=dialog] input")]
			.filter(
				(field) =>
					field.checkVisibility() && field.value && field.type !== "checkbox",
			)
			.map(
				(field) =>
					`${(field.labels?.[0]?.textContent ?? field.getAttribute("aria-label") ?? "(no label)").trim()}=${JSON.stringify(field.value)}`,
			),
	);

/** Every visible text of the page, the app's own bar and open dialogs included. */
const look = async (what, cut = 2500) => {
	const text = oneLine(await page.locator("body").innerText());
	say(`  screen, ${what} (${new URL(page.url()).pathname}):`);
	say(`    text: ${text.slice(0, cut)}`);
	const filled = await fields();
	if (filled.length) say(`    fields: ${filled.join("; ").slice(0, 1200)}`);
	say(`    buttons: ${(await buttons(page)).join(", ").slice(0, 900)}`);
	if (await page.getByRole("dialog").count())
		say(`    dialog: ${await dialogText(page)}`);
};

/** Whether a control can be used; where it cannot, what the page shows about it. */
const usable = async (what, control) => {
	const there = await control
		.waitFor({ timeout: 5000 })
		.then(() => true)
		.catch(() => false);
	if (!there) {
		say(
			`  screen: ${what}: the page (${new URL(page.url()).pathname}) has no such control`,
		);
		await look("the page without that control", 900);
		return false;
	}
	if (await control.isEnabled()) return true;
	await control.hover({ force: true });
	await page.waitForTimeout(800);
	const tips = await page.getByRole("tooltip").allInnerTexts();
	say(
		`  screen: ${what}: the control is there and greyed out; its tooltip says ${tips.length ? JSON.stringify(tips.map(oneLine)) : "nothing (no tooltip opens)"}`,
	);
	if (!tips.length) {
		const lines = (await page.locator("body").innerText())
			.split("\n")
			.map((line) => line.trim());
		const reasons = lines.filter((line) =>
			/premium|licen[sc]e|permission|not allowed/i.test(line),
		);
		say(`    lines of the page that give a reason: ${JSON.stringify(reasons)}`);
	}
	await page.mouse.move(0, 0);
	return false;
};

const then = async (action) => {
	await action();
	await settle(page);
};

const steps = {
	goto: async ({ path }) => goTo(page, path),
	look: async ({ what, cut }) => look(what, cut),
	reload: async () => then(() => page.reload()),
	wait: async ({ seconds }) => page.waitForTimeout(seconds * 1000),
	changeWord: async ({ seeded, word }) => {
		const field = page.getByRole("textbox", { name: seeded, exact: true });
		if (!(await usable(`the field of the word "${seeded}"`, field))) return;
		if (!(await usable('"Save Configuration"', terms.saveWordsButton))) return;
		await then(() => terms.changeWord(seeded, word));
	},
	addLevel: async (names) => then(() => terms.addLevelOnTop(names)),
	renameLevel: async ({ ordinal, names }) => {
		const button = terms.editLevelButton(ordinal);
		if (!(await usable(`"Edit" of level ${ordinal}`, button))) return;
		await then(async () =>
			(await terms.openRenameLevel(ordinal)).saveNames(names),
		);
	},
	removeLevel: async () => then(() => terms.removeTopLevel()),
	addBlackout: async ({ name, start, end }) => {
		if (
			!(await usable('"Add Blackout Period"', calendar.addBlackoutPeriodButton))
		)
			return;
		await then(async () => {
			const form = await calendar.addBlackoutPeriod();
			await form.addBlackoutPeriod(name, start, end);
			await form.saveBlackoutPeriod();
		});
	},
	addRule: async (rule) => {
		if (!(await usable('"Add Recurring Rule"', calendar.addRecurringRuleButton)))
			return;
		await then(async () => {
			const form = await calendar.addRecurringRule();
			await form.configureRule(rule);
			await form.saveRule();
		});
	},
	deleteEntry: async ({ description }) =>
		then(() => calendar.deleteEntry(description)),
	switches: async () =>
		say(`  screen, the switches: ${(await refresh.switchStates()).join("; ")}`),
	pressSwitch: async ({ key }) => {
		if (!(await usable(`the switch ${key}`, refresh.switchOf(key)))) return;
		await then(() => refresh.pressSwitch(key));
	},
	freshness: async ({ level, minutes }) => {
		const field = page
			.getByTestId(`data-freshness-${level}`)
			.getByRole("spinbutton");
		if (!(await usable(`the freshness field of level ${level}`, field))) return;
		await then(() => refresh.enterFreshnessMinutes(level, minutes));
	},
	updateAll: async () => then(() => app.updateAllButton.click()),
	addType: async ({ connection, unit, type }) =>
		then(async () => {
			await mapping.openConnection(connection);
			await mapping.addType(unit, type).catch(async () => {
				say(
					`  screen: after Add, the dialog stays open and reads: ${await dialogText(page)}`,
				);
			});
		}),
	mappingOf: async ({ connection }) =>
		then(() => mapping.openConnection(connection)),
	removeType: async ({ type }) => then(() => mapping.pressRemoveType(type)),
	retry: async () => {
		if (await usable('"Retry" in the dialog', removal.retryButton))
			await then(() => removal.retryButton.click());
	},
	cancel: async () => then(() => removal.cancel()),
	confirm: async () => {
		if (await usable('"Remove" in the dialog', removal.removeButton))
			await then(() => removal.removeButton.click());
	},
	chooseEstimation: async ({ field, as }) =>
		then(() => mapping.setTheTeamsEstimationDefault(field, as)),
	saveDefault: async ({ unit }) => then(() => mapping.pressSaveDefault(unit)),
	// Reads the question a Save asks, answers it with Save, and prints what the page says then.
	answerDefaultQuestion: async () => {
		const question = mapping.defaultQuestion;
		if ((await question.count()) === 0) {
			say("  screen: Save asked no question");
		} else {
			say(`  screen, the question: ${oneLine(await question.innerText())}`);
			await then(() =>
				question.getByRole("button", { name: "Save", exact: true }).click(),
			);
			await page.waitForTimeout(2000);
		}
		say(
			`    then, error messages: ${JSON.stringify((await page.getByRole("alert").allInnerTexts()).map(oneLine))}; dialog: ${await dialogText(page)}`,
		);
		await look("after Save", 1500);
	},
	defaultsBlock: async ({ unit }) => {
		say(
			`  screen, the defaults of the ${unit} level: ${oneLine(await mapping.levelDefaults(unit).innerText())}`,
		);
		say(
			`    error messages on the page: ${JSON.stringify((await page.getByRole("alert").allInnerTexts()).map(oneLine))}; dialog: ${await dialogText(page)}`,
		);
	},
	copyOpen: async ({ connection }) => {
		await mapping.openConnection(connection);
		const button = mapping.panel.getByRole("button", {
			name: "Copy mapping from…",
		});
		if (!(await usable('"Copy mapping from…"', button))) return;
		const copying = await mapping.openCopyMappingFrom();
		await settle(page);
		say(
			`  screen, offered under From: ${JSON.stringify(await copying.offeredSources())}`,
		);
		say(`    the dialog: ${await dialogText(page)}`);
	},
	copyFrom: async ({ source }) =>
		then(() => new CopyMappingDialog(page).chooseSource(source)),
	copyRead: async () =>
		say(`  screen, the copy dialog: ${await dialogText(page)}`),
	copyConfirm: async () => {
		const copying = new CopyMappingDialog(page);
		if (await usable('"Copy mapping"', copying.copyButton))
			await then(() => copying.copyButton.click());
		say(`    after "Copy mapping": ${await dialogText(page)}`);
	},
	// Every line of the page that holds one of the words, so the reader sees which word the page uses where.
	mentions: async ({ words }) => {
		const lines = (await page.locator("body").innerText())
			.split("\n")
			.map((line) => line.trim());
		const found = lines.filter((line) =>
			words.some((word) => line.toLowerCase().includes(word.toLowerCase())),
		);
		say(
			`    ${new URL(page.url()).pathname} mentions, of ${words.join(", ")}: ${[...new Set(found)].slice(0, 25).join(" | ") || "none"}`,
		);
	},
	itemsDialog: async ({ widget, words }) => {
		const widgets = await new MetricsPage(page, "team").switchCategory(
			"flow-overview",
		);
		const wanted = widgets.find((one) =>
			one.Id.toLowerCase().includes(widget),
		);
		if (!wanted) {
			say(`    no widget whose id holds ${widget}`);
			return;
		}
		const items = await wanted.openDialog();
		say(`    the dialog of its items: ${await dialogText(page)}`);
		const text = (await items.dialog.innerText()).toLowerCase();
		say(
			`    that dialog mentions: ${words.filter((word) => text.includes(word.toLowerCase())).join(", ") || "none of the words"}`,
		);
		await items.close();
	},
	markedDays: async ({ category, picture }) => {
		const metrics = new MetricsPage(page, "team");
		const widgets = await metrics.switchCategory(category);
		await settle(page);
		for (const widget of widgets) {
			if ((await widget.Widget.count()) === 0) continue;
			await widget.Widget.scrollIntoViewIfNeeded();
			await widget.waitUntilLoaded().catch(() => {});
			const state = await widget.Frame.getAttribute("data-widget-status").catch(
				() => "no frame",
			);
			say(
				`    ${widget.Name}: ${state}, days marked as blackout days: ${await widget.markedBlackoutDays.count()}`,
			);
		}
		await page.screenshot({ path: picture, fullPage: true });
		say(`    picture: ${picture}`);
	},
	somebodyElse: async (request) => somebodyElse(request),
	// Requests whose body or address holds the given word are answered as a broken server would.
	disturb: async ({ word }) =>
		page.route(/\/api\//, (route) =>
			`${route.request().url()} ${route.request().postData() ?? ""}`.includes(
				word,
			)
				? route.fulfill({ status: 500, body: "broken on purpose" })
				: route.fallback(),
		),
	mend: async () => page.unroute(/\/api\//),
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
	}
}
await browser.close();
