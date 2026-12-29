// Opens every tab of a unit, and every category of its Metrics tab, of a running Lighthouse in a real browser and prints
// each request the pages send to the API. Started by graphql-flow-metrics-show.py, which signs the browser in with a key.
// Usage: node flow-metrics-page-requests.mjs <repository> <address> page-requests, with the key in EXAMINE_KEY and the
// units to open as JSON in EXAMINE_DETAILS
import { createRequire } from "node:module";

const [repository, address] = process.argv.slice(2);
const require = createRequire(
	`${repository}/Lighthouse.EndToEndTests/package.json`,
);
const { chromium } = require("@playwright/test");
const say = (text) => console.log(text);
const { units } = JSON.parse(process.env.EXAMINE_DETAILS);

const browser = await chromium.launch();
const context = await browser.newContext({
	viewport: { width: 1920, height: 1080 },
	extraHTTPHeaders: { "X-Api-Key": process.env.EXAMINE_KEY },
});
const page = await context.newPage();
// Otherwise a notice about a newer released version covers the page.
await page.route(/\/version\/hasupdate$/i, (route) =>
	route.fulfill({ json: false }),
);

let seen = [];
const all = [];
page.on("request", (request) => {
	const path = new URL(request.url()).pathname;
	if (!path.startsWith("/api/")) {
		return;
	}
	const operations = path.endsWith("/graphql")
		? [request.postDataJSON()]
				.flat()
				.map(
					(body) =>
						body?.operationName ??
						/(?:query|mutation)\s+(\w+)/.exec(body?.query)?.[1],
				)
		: [];
	const line = `${request.method()} ${path}${operations.length > 0 ? ` (${operations.join(", ")})` : ""}`;
	seen.push(line);
	all.push(path);
});

const settle = async () => {
	await page.waitForLoadState("networkidle", { timeout: 60000 });
	await page
		.locator('[data-widget-status="loading"]')
		.first()
		.waitFor({ state: "detached", timeout: 60000 })
		.catch(() => say("      (something was still loading after a minute)"));
	await page.waitForLoadState("networkidle", { timeout: 60000 });
};

const printSeen = async (what) => {
	const widgets = await page.locator("[data-widget-status]").count();
	const ready = await page.locator('[data-widget-status="ready"]').count();
	say(
		`    ${what}: ${widgets} charts and tiles in sight, ${ready} of them ready`,
	);
	const counts = new Map();
	for (const line of seen) {
		counts.set(line, (counts.get(line) ?? 0) + 1);
	}
	for (const line of [...counts.keys()].sort()) {
		say(`      ${line}${counts.get(line) > 1 ? ` x${counts.get(line)}` : ""}`);
	}
	if (counts.size === 0) {
		say("      (nothing new was asked)");
	}
	seen = [];
};

for (const { level, number, name } of units) {
	say(`\n  Level ${level}, number ${number} (${name})`);
	await page.goto(`${address}/levels/${level}/units/${number}`);
	await page.getByRole("tab").first().waitFor({ timeout: 60000 });
	await settle();
	await printSeen("the page opens");
	// By position: the names are shown in capitals, which is not how the page writes them.
	const tabs = page.getByRole("tablist").first().getByRole("tab");
	for (let position = 0; position < (await tabs.count()); position++) {
		const tab = (await tabs.nth(position).innerText()).trim();
		if (!(await tabs.nth(position).isEnabled())) {
			say(`    tab ${tab}: switched off on this instance`);
			continue;
		}
		await tabs.nth(position).click();
		await settle();
		await printSeen(`tab ${tab}`);
		const categories = page.locator('[data-testid^="category-chip-"]');
		for (let index = 0; index < (await categories.count()); index++) {
			const category = (await categories.nth(index).innerText()).trim();
			await categories.nth(index).click();
			await settle();
			await printSeen(`tab ${tab}, category ${category}`);
		}
		const history = page.getByLabel("Historical Window (Days)");
		if ((await history.count()) > 0) {
			await history.first().fill("30");
			await page.waitForTimeout(1500);
			await settle();
			await printSeen(`tab ${tab}, a backtest over 30 days`);
		}
	}
}

const metrics = () => all.filter((path) => path.includes("/metrics"));
say(
	`\n  Requests to the API in all: ${all.length}, to /api/graphql: ${all.filter((path) => path.endsWith("/graphql")).length}, to an address with /metrics in it: ${metrics().length}`,
);
for (const path of new Set(metrics())) {
	say(`    ${path}`);
}
// Shows that the list above would name such a request: this one is sent from the page by this command itself.
const { level, number } = units[0];
const kind = level === 1 ? "teams" : "portfolios";
const probe = `/api/latest/${kind}/${number}/metrics/throughput?startDate=2026-01-01&endDate=2026-01-02`;
const status = await page.evaluate(
	async (path) => (await fetch(path)).status,
	probe,
);
say(
	`  To check the counting, this command now sends one such request from the page itself: status ${status}, counted: ${metrics().length}`,
);
await browser.close();
