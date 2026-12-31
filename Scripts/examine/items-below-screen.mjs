// Reads the lists of items of a running Lighthouse in a real browser, through the page objects of the E2E tests, and
// prints what a person sees there. Started by items-below-show.py, which also compiles those page objects.
// Usage: node items-below-screen.mjs <repository> <address> steps, with the compiled page objects in EXAMINE_PAGES and the
// steps, the people's keys and the folder for the pictures as JSON in EXAMINE_DETAILS
import { mkdirSync } from "node:fs";
import { createRequire } from "node:module";
import { details, oneLine, open, run, say, settle } from "./report-screen.mjs";

const require = createRequire(`${process.env.EXAMINE_PAGES}/`);
const { LighthousePage } = require("./tests/models/app/LighthousePage.js");
const { MetricsCategories, MetricsWidgetNames } = require("./tests/models/metrics/MetricsPage.js");
const { PortfolioDetailPage } = require("./tests/models/portfolios/PortfolioDetailPage.js");
const { ReportPage } = require("./tests/models/reports/ReportPage.js");
const { TeamDetailPage } = require("./tests/models/teams/TeamDetailPage.js");

const pages = {};
const pageOf = async (who = "") => {
	if (!pages[who]) {
		pages[who] = await open(details.people?.[who]);
		// Wide enough that every column is on screen at once.
		await pages[who].setViewportSize({ width: 2560, height: 1440 });
	}
	return pages[who];
};

let pictures = details.firstPicture;
const picture = async (page) => {
	mkdirSync(details.pictures, { recursive: true });
	const path = `${details.pictures}/${String(pictures++).padStart(2, "0")}.png`;
	await page.screenshot({ path });
	say(`    picture: ${path}`);
};

const addressOf = (address) => {
	if (address === null) return "[plain text, no link]";
	return address === "" ? "[a link without an address]" : `[link to ${address}]`;
};
const linked = ({ text, address }) => `${text || "(empty)"} ${addressOf(address)}`;

const openUnit = async (page, { unit, isLeaf }) => {
	const overview = await new LighthousePage(page).open();
	await overview.openUnitOfLevel(unit);
	return isLeaf ? new TeamDetailPage(page) : new PortfolioDetailPage(page).waitUntilFeatureListReady();
};

/** The unit's list of items, the completed ones included. */
const openList = async (page, where) => {
	const unit = await openUnit(page, where);
	if (where.isLeaf) await unit.goToFeatures();
	const list = await unit.itemList.waitUntilShown();
	await list.showCompleted();
	await settle(page);
	return { unit, list };
};

const showRow = (row) => {
	say(`    ${linked(row.name)}`);
	if (row.progress) say(`        Progress: ${row.progress.join("  //  ") || "(nothing)"}`);
	if (row.parent) say(`        Parent: ${linked(row.parent)}`);
	if (row.activeWork) say(`        Active Work: ${row.activeWork}`);
	say(`        Warnings: ${row.warnings}`);
	say(`        Forecasted Start: ${row.forecastedStart || "(empty)"}; Forecasted Completion: ${row.forecastedCompletion || "(empty)"}; State: ${row.state}`);
};

const cellsOf = (row) =>
	Object.entries(row)
		.map(([column, value]) => `${column}: ${/Name$|^Parent$/.test(column) ? linked(value) : value.text || "(empty)"}`)
		.join("; ");

const showDialog = async (page, dialog) => {
	await settle(page);
	say(`    the dialog "${oneLine(await dialog.title.innerText())}" lists ${await dialog.countRows()} item(s)`);
	for (const row of await dialog.readRows()) say(`      ${cellsOf(row)}`);
	for (const sentence of [dialog.sentenceForNoItems, dialog.hiddenItemsLine]) {
		if (await sentence.count()) say(`      it says: ${await sentence.innerText()}`);
	}
	await picture(page);
};

const widgetOf = async (page, where, name, category) => {
	const metrics = await (await openUnit(page, where)).goToMetrics();
	return metrics.getWidgetByName(MetricsWidgetNames[name], await metrics.switchCategory(MetricsCategories[category]));
};

/** The dialog behind "View Data" of a tile, or nothing when the tile offers none. */
const viewDataOf = async (page, tile) => {
	await tile.waitUntilLoaded();
	if (!(await tile.ViewDataButton.count())) {
		say(`    the tile "${tile.Name}" offers no 'View Data'`);
		await picture(page);
		return null;
	}
	return (await tile.openDialog()).waitUntilLoaded();
};

const steps = {
	say: async (_page, { text }) => say(text),

	/** Every row of a unit's list, or only those of the items named. */
	"read the list": async (page, { items, ...where }) => {
		const { unit, list } = await openList(page, where);
		if (unit.notes) {
			for (const note of await unit.notes.allInnerTexts()) say(`    a note above the list: ${oneLine(note)}`);
		}
		const instead = await list.sentenceInsteadOfRows();
		if (instead) say(`    no row; the list says: ${instead}`);
		if (!items) {
			for (const row of await list.rows.all()) showRow(await list.readRow(row));
		}
		for (const item of items ?? []) {
			const row = list.rowOf(item);
			if (await row.count()) showRow(await list.readRow(row.first()));
			else say(`    ${item} is not in this list`);
		}
		await picture(page);
	},

	"open the details": async (page, { item, column, ...where }) => {
		const { list } = await openList(page, where);
		if (!(await list.rowOf(item).count())) {
			say(`    ${item} is not in this list, so there is nothing to open`);
			return;
		}
		if (!(await list.detailsButtonOf(item).count())) {
			say(`    the row of ${item} offers no button that opens a list`);
			return;
		}
		const dialog = await list.openDetailsOf(item);
		if (column && (await dialog.countRows())) await dialog.showColumn(column);
		await showDialog(page, dialog);
		await dialog.close();
	},

	"open View Data": async (page, { widget, category, column, ...where }) => {
		const dialog = await viewDataOf(page, await widgetOf(page, where, widget, category));
		if (!dialog) return;
		if (column && (await dialog.countRows())) await dialog.showColumn(column);
		await showDialog(page, dialog);
		await dialog.close();
	},

	"read the blocked items": async (page, where) => {
		const tile = await widgetOf(page, where, "BlockedItemsOverview", "FlowOverview");
		say(`    the tile "${tile.Name}" shows ${await tile.getBlockedOverviewCount()}`);
		const dialog = await viewDataOf(page, tile);
		if (!dialog) return;
		await showDialog(page, dialog);
		await dialog.close();
	},

	"read the refinement list": async (page, where) => {
		const refinement = await (await openUnit(page, where)).goToRefinement();
		await refinement.firstWorkItemRow.waitFor();
		await settle(page);
		for (const { name, parent } of await refinement.readNamesAndParents()) {
			say(`    ${linked(name)}; Parent: ${linked(parent)}`);
		}
		await picture(page);
	},

	"read the report": async (page, { path, section }) => {
		await page.goto(path);
		const report = await new ReportPage(page).waitUntilReady();
		await settle(page);
		for (const row of await report.readItemList(section)) say(`    ${cellsOf(row)}`);
		await picture(page);
	},

	"look for": async (page, { items, units }) => {
		const lookIn = async (list, place, item) => {
			await list.search(item);
			await page.waitForTimeout(600);
			const found = [];
			for (const row of await list.rows.all()) found.push((await list.readRow(row)).name.text);
			const seen = found.length ? `${found.length} row(s): ${found.join(", ")}` : `no row; it says: ${await list.sentenceInsteadOfRows()}`;
			say(`      ${place}, box "${await list.searchBoxName()}": ${seen}`);
			say(`          a row of ${item} itself: ${(await list.rowOf(item).count()) ? "yes" : "no"}`);
		};
		const lighthouse = new LighthousePage(page);
		for (const item of items) {
			say(`    typing ${item} into the search`);
			const overview = await lighthouse.open();
			await overview.levelTableTitles();
			await overview.search(item);
			await page.waitForTimeout(600);
			say(`      the Overview, which lists units: ${(await overview.unitNamesShown()).map(oneLine).join(", ") || "nothing is left"}`);
			const list = await (await lighthouse.goToFeatures("Features")).itemList.waitUntilShown();
			await list.showCompleted();
			await lookIn(list, "the page Features, which lists the items of all units", item);
			await picture(page);
		}
		for (const where of units) {
			const { list } = await openList(page, where);
			for (const item of items) await lookIn(list, `the list of ${where.unit}`, item);
			await picture(page);
		}
	},
};

await run({
	steps: async () => {
		for (const [name, { who, ...given } = {}] of details.steps) {
			if (!steps[name]) throw new Error(
					`there is no step "${name}", so the topic cannot go on. Use one of these in items-below-show.py: ${Object.keys(steps).join(", ")}`,
				);
			await steps[name](await pageOf(who), given);
		}
	},
});
