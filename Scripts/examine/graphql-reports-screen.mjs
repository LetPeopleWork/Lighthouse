// Opens the Reports tab of units of a running Lighthouse in a real browser and prints what a person sees there.
// Started by graphql-reports-show.py, which signs the browser in with an API key.
// Usage: node graphql-reports-screen.mjs <repository> <address> <tabs|right-removed|slow-and-failing|address-bar>, with the
// key in the variable EXAMINE_KEY (empty for nobody signed in) and the details of the scenario as JSON in EXAMINE_DETAILS
import { createRequire } from "node:module";

const [repository, address, scenario] = process.argv.slice(2);
const require = createRequire(
	`${repository}/Lighthouse.EndToEndTests/package.json`,
);
const { chromium } = require("@playwright/test");
const say = (text) => console.log(text);
const key = process.env.EXAMINE_KEY;
const details = JSON.parse(process.env.EXAMINE_DETAILS);

// The list is asked for at one of these, depending on the version of the pages.
const LIST_REQUEST =
	/\/api\/graphql$|\/api\/latest\/levels\/\d+\/units\/\d+\/reports$/;
const PAGE_TIMEOUT = 60000;

/** What the tab shows at this moment, read in one go so that no two parts are from different moments. */
const lookAt = (page) =>
	page.evaluate(() => {
		const visible = (element) => element.checkVisibility();
		const list = document.querySelector('[data-testid="reports-list"]');
		const alerts = [...document.querySelectorAll('[role="alert"]')]
			.filter(visible)
			.map((alert) => alert.innerText.trim().replace(/\s+/g, " "));
		if (!list) {
			return { list: "there is no list of reports on the page", alerts };
		}
		const body = list.querySelector('[data-testid^="widget-shell-body"]');
		// A table that is no longer shown stays in the page, so its mere presence says nothing.
		const table = list.querySelector('[role="grid"]');
		return {
			state: list.dataset.widgetStatus,
			spinners: [...list.querySelectorAll('[role="progressbar"]')].filter(
				visible,
			).length,
			"opacity of the content": body && getComputedStyle(body).opacity,
			rows: [...list.querySelectorAll('[role="row"]')]
				.filter(visible)
				.map((row) =>
					[...row.querySelectorAll('[role="columnheader"],[role="gridcell"]')]
						.map((cell) => cell.innerText.trim())
						.join(" | "),
				),
			text:
				table && visible(table)
					? undefined
					: list.innerText.trim().replace(/\s+/g, " "),
			alerts,
		};
	});

const print = ({ rows = [], alerts, ...rest }, indent = "    ") => {
	say(
		`${indent}${Object.entries(rest)
			.filter(([, value]) => value !== undefined && value !== null)
			.map(([name, value]) => `${name}: ${JSON.stringify(value)}`)
			.join(", ")}`,
	);
	for (const row of rows) {
		say(`${indent}  | ${row} |`);
	}
	if (alerts.length > 0) {
		say(`${indent}messages on the page: ${JSON.stringify(alerts)}`);
	}
};

const tabAddress = (level, number) =>
	`${address}/levels/${level}/units/${number}/reports`;

const settled = async (page) => {
	await page
		.locator(
			'[data-testid="reports-list"]:not([data-widget-status="loading"]), [data-testid$="no-access-alert"]',
		)
		.first()
		.waitFor({ timeout: PAGE_TIMEOUT });
	await page.waitForTimeout(500);
};

/** Prints the look each time it changes, with the seconds since the start, until nothing changed for a while. */
const watch = async (page, asked) => {
	const start = Date.now();
	let last;
	let changedAt = start;
	while (Date.now() - changedAt < 7000 && Date.now() - start < 30000) {
		const look = await lookAt(page);
		const text = JSON.stringify(look);
		if (text !== last) {
			last = text;
			changedAt = Date.now();
			say(
				`    after ${((changedAt - start) / 1000).toFixed(1)} s, ${asked.count} requests for the list sent:`,
			);
			print(look, "      ");
		}
		await page.waitForTimeout(100);
	}
};

const browser = await chromium.launch();
const open = async () => {
	const context = await browser.newContext({
		viewport: { width: 1920, height: 1080 },
		extraHTTPHeaders: key ? { "X-Api-Key": key } : {},
	});
	const page = await context.newPage();
	// Otherwise a notice about a newer released version covers the page.
	await page.route(/\/version\/hasupdate$/i, (route) =>
		route.fulfill({ json: false }),
	);
	return page;
};

const leaveTheTab = async (page) => {
	await page
		.getByRole("tab")
		.filter({ hasNotText: /reports/i })
		.and(page.locator(":enabled"))
		.first()
		.click();
	await page
		.getByTestId("reports-list")
		.waitFor({ state: "detached", timeout: 20000 });
};
const comeBack = (page) => page.getByRole("tab", { name: /reports/i }).click();

const isGraphQl = (request) => request.url().endsWith("/api/graphql");
const anError = { message: "Unexpected Execution Error", path: ["unit"] };
const noReports = {
	reports: { reports: [] },
	reportCreation: { blockedByLimit: false, freeLimit: 1 },
};
const WAYS_TO_DISTURB = [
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
			route.fulfill({ json: { errors: [anError], data: { unit: null } } }),
	},
	{
		what: "The server answers 200 with an error in it beside an empty list",
		onlyGraphQl: true,
		answer: (route) =>
			route.fulfill({
				json: { errors: [anError], data: { unit: noReports } },
			}),
	},
];

const scenarios = {
	tabs: async () => {
		const page = await open();
		for (const [level, number] of details.units) {
			await page.goto(tabAddress(level, number));
			await settled(page);
			say(`  level ${level}, number ${number}:`);
			print(await lookAt(page));
		}
	},

	"right-removed": async () => {
		const { level, number, remove, adminKey } = details;
		const page = await open();
		await page.goto(tabAddress(level, number));
		await settled(page);
		say("  The open tab:");
		print(await lookAt(page));
		await leaveTheTab(page);
		const removed = await fetch(address + remove, {
			method: "DELETE",
			headers: { "X-Api-Key": adminKey },
		});
		say(
			`  Sam looks at another tab of the unit. Alex removes the right: status ${removed.status}. Sam goes back to the Reports tab:`,
		);
		const asked = { count: 0 };
		page.on("request", (request) => {
			if (LIST_REQUEST.test(request.url())) asked.count++;
		});
		page.on("response", async (answer) => {
			if (LIST_REQUEST.test(answer.url())) {
				say(
					`    the browser received: status ${answer.status()}, ${await answer.text()}`,
				);
			}
		});
		await comeBack(page);
		await watch(page, asked);
		await page.reload();
		await settled(page);
		say("  Sam opens the page again:");
		print(await lookAt(page));
	},

	"slow-and-failing": async () => {
		const { level, number } = details;
		const first = await open();
		let usesGraphQl = false;
		first.on("request", (request) => {
			usesGraphQl ||= isGraphQl(request);
		});
		await first.goto(tabAddress(level, number));
		await settled(first);
		say(
			`  These pages ask for the list over ${usesGraphQl ? "GraphQL" : "REST"}. Undisturbed:`,
		);
		print(await lookAt(first));
		await first.context().close();

		for (const { what, answer, onlyGraphQl } of WAYS_TO_DISTURB) {
			if (onlyGraphQl && !usesGraphQl) {
				say(`\n  == ${what}: not possible here, REST answers with a status`);
				continue;
			}
			say(`\n  == ${what}`);
			const page = await open();
			const asked = { count: 0 };
			const disturb = async () => {
				asked.count = 0;
				await page.route(LIST_REQUEST, (route) => {
					asked.count++;
					return answer(route);
				});
			};
			await disturb();
			await page.goto(tabAddress(level, number));
			await page.getByTestId("reports-list").waitFor({ timeout: PAGE_TIMEOUT });
			say("    The page is opened there, with no list read before:");
			await watch(page, asked);
			await page.unroute(LIST_REQUEST);
			await page.reload();
			await settled(page);
			await leaveTheTab(page);
			await disturb();
			await comeBack(page);
			say("    The list was read before, and the reader comes back to the tab:");
			await watch(page, asked);
			await page.context().close();
		}
	},

	"address-bar": async () => {
		const page = await open();
		for (const path of details.paths) {
			const answer = await page.goto(address + path).catch((failure) => failure);
			const shown =
				answer instanceof Error
					? answer.message.split("\n")[0]
					: `status ${answer.status()}, address now ${page.url()}, text on the page ${JSON.stringify((await page.locator("body").innerText()).slice(0, 300))}`;
			say(`  ${details.who}, ${decodeURIComponent(path)}: ${shown}`);
		}
	},
};

try {
	await scenarios[scenario]();
} finally {
	await browser.close();
}
