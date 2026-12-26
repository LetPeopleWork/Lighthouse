// Opens Refresh History of a running Lighthouse in a real browser and prints what a person sees there.
// Started by refresh-history-show.py.
// Usage: node refresh-history-screen.mjs <repository> <address> <names|slow-and-failing>, with the details of the
// scenario as JSON in EXAMINE_DETAILS
import { createRequire } from "node:module";

const [repository, address, scenario] = process.argv.slice(2);
const require = createRequire(
	`${repository}/Lighthouse.EndToEndTests/package.json`,
);
const { chromium } = require("@playwright/test");
const say = (text) => console.log(text);
const details = JSON.parse(process.env.EXAMINE_DETAILS);
const LEVELS = /\/api\/latest\/levels$/;
const HISTORY = /\/systeminfo\/refreshlog$/i;

const browser = await chromium.launch();

const open = async (prepare = async () => {}) => {
	const page = await browser.newPage({
		viewport: { width: 1920, height: 1080 },
	});
	// Otherwise a notice about a newer released version covers the page.
	await page.route(/\/version\/hasupdate$/i, (route) =>
		route.fulfill({ json: false }),
	);
	await prepare(page);
	await page.goto(`${address}/settings/system/refresh-history`);
	return page;
};

const panelOf = (page) => page.getByTestId("refresh-history-panel");
const listOf = (page) => panelOf(page).getByRole("combobox");

// Icons are drawings as well, but only a chart has text in it.
const chartOf = (page) => panelOf(page).locator("svg:has(text)").first();

const axisNames = (page) =>
	chartOf(page).locator(".MuiChartsAxis-label").allTextContents();

const captions = async (page) =>
	(await panelOf(page).innerText())
		.split("\n")
		.filter((line) => /^(Total|Avg|Min|Max) /.test(line));

const look = async (page, when) => {
	const panel = panelOf(page);
	const shown = (await panel.count()) > 0;
	const spinners = shown ? await panel.getByRole("progressbar").count() : 0;
	const text = shown ? (await panel.innerText()).replace(/\s+/g, " ") : "";
	say(`  ${when}: spinners ${spinners}, text ${JSON.stringify(text)}`);
};

const entries = async (page) => {
	await listOf(page).click();
	const all = await page.getByRole("option").allInnerTexts();
	await page.keyboard.press("Escape");
	return all;
};

const printEntries = async (page) => {
	await listOf(page).waitFor({ timeout: 60000 });
	say("  the Entity list, from top to bottom:");
	for (const entry of await entries(page)) {
		say(`    ${entry}`);
	}
};

const names = async () => {
	const page = await open();
	await printEntries(page);
	// An axis leaves out a label that has no room, so each bar is pointed at and its own label is read.
	const bars = chartOf(page);
	await bars.waitFor();
	const box = await bars.boundingBox();
	const found = [];
	for (let x = box.x + 75; x < box.x + box.width - 90; x += 12) {
		await page.mouse.move(x, box.y + box.height / 2);
		await page.waitForTimeout(60);
		const tip = page.locator(".MuiChartsTooltip-root").first();
		if ((await tip.count()) > 0) {
			const label = (await tip.innerText()).split("\n")[0].trim();
			if (found.at(-1) !== label) {
				found.push(label);
			}
		}
	}
	say(`  the bars, from left to right: ${JSON.stringify(found)}`);
	say(
		`  the overview's captions: ${JSON.stringify(await captions(page))}, its axes: ${JSON.stringify(await axisNames(page))}`,
	);
	await page.mouse.move(5, 5);
	for (const unit of details.oneUnitPerLevel) {
		await listOf(page).click();
		await page
			.getByRole("option")
			.filter({ hasText: unit })
			.filter({ hasNotText: "Forecast" })
			.first()
			.click();
		await panelOf(page).getByText("Total Runs").waitFor();
		say(
			`  ${await listOf(page).innerText()} chosen, its captions: ${JSON.stringify(await captions(page))}, the chart's axes: ${JSON.stringify(await axisNames(page))}`,
		);
	}
};

const heldBack = (address_) => async (page) => {
	await page.route(address_, async (route) => {
		await new Promise((done) => setTimeout(done, 6000));
		await route.continue();
	});
};

const refused = (address_) => async (page) => {
	await page.route(address_, (route) => route.fulfill({ status: 500 }));
};

const slowAndFailing = async () => {
	for (const [what, request] of [
		["the level names", LEVELS],
		["the history", HISTORY],
	]) {
		say(`\n${what} take 6 seconds to arrive:`);
		const page = await open(heldBack(request));
		await page.waitForTimeout(2500);
		await look(page, "after about 2.5 s");
		await listOf(page).waitFor({ timeout: 60000 });
		await printEntries(page);
		say(`\n${what} cannot be read:`);
		const broken = await open(refused(request));
		await broken.waitForTimeout(4000);
		await look(broken, "after 4 s");
		if ((await listOf(broken).count()) > 0) {
			await printEntries(broken);
		}
	}
};

try {
	await (scenario === "names" ? names() : slowAndFailing());
} finally {
	await browser.close();
}
