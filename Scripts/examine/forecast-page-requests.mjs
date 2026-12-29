// Opens the Forecast tab of a unit of a running Lighthouse in a real browser and prints the requests it sends, the
// headings and messages it shows. Started by graphql-forecasts-show.py, which signs the browser in with a key.
// Usage: node forecast-page-requests.mjs <repository> <address> <requests|late|late-check|failures|readers|update|features|outcomes>, with the key in
// EXAMINE_KEY and the unit or units to open as JSON in EXAMINE_DETAILS
import { createRequire } from "node:module";

const [repository, address, scenario] = process.argv.slice(2);
const require = createRequire(
	`${repository}/Lighthouse.EndToEndTests/package.json`,
);
const { chromium } = require("@playwright/test");
const say = (text) => console.log(text);
const details = JSON.parse(process.env.EXAMINE_DETAILS);
const FORECASTS = [
	"ManualForecast",
	"NewItemForecast",
	"Backtest",
	"RealityCheck",
];
const HEADING =
	/When will|How Many|How many|will you|likel|chance|Forecast Backtesting|not enough|Not enough|no data|No data|Actual|sufficient/i;

const browser = await chromium.launch();

const nameOf = (request) => {
	const body = request.postDataJSON?.() ?? {};
	return (
		body.operationName ??
		/(?:query|mutation)\s+(\w+)/.exec(body.query)?.[1] ??
		""
	);
};

const open = async (timezoneId = "UTC", clock, showRequests = true) => {
	const context = await browser.newContext({
		viewport: { width: 1920, height: 1400 },
		locale: "en-US",
		timezoneId,
		extraHTTPHeaders: { "X-Api-Key": process.env.EXAMINE_KEY },
	});
	const page = await context.newPage();
	if (clock) {
		await page.clock.setFixedTime(new Date(clock));
	}
	await page.route(/\/version\/hasupdate$/i, (route) =>
		route.fulfill({ json: false }),
	);
	page.on("request", (request) => {
		const path = new URL(request.url()).pathname;
		if (
			!showRequests ||
			!path.startsWith("/api/") ||
			!/graphql|forecast/i.test(path)
		) {
			return;
		}
		const variables = path.endsWith("/graphql")
			? ` ${nameOf(request)} ${JSON.stringify(request.postDataJSON()?.variables ?? {})}`
			: "";
		say(`      sent ${request.method()} ${path}${variables}`);
	});
	return page;
};

const settle = async (page) => {
	await page.waitForTimeout(2000);
	await page
		.waitForLoadState("networkidle", { timeout: 60000 })
		.catch(() => say("      (the network was still busy after a minute)"));
};

const shown = async (page, what) => {
	const lines = (await page.locator("body").innerText())
		.split("\n")
		.map((line) => line.trim())
		.filter((line) => line !== "");
	const picked = lines.flatMap((line, at) =>
		HEADING.test(line) ? [lines.slice(at, at + 5).join(" | ")] : [],
	);
	say(`    on the page ${what}:`);
	for (const line of picked) {
		say(`      ${line.slice(0, 200)}`);
	}
	const alerts = await page.getByRole("alert").allInnerTexts();
	say(
		`      messages: ${alerts.length === 0 ? "none" : alerts.map((text) => text.replaceAll("\n", " ")).join(" / ")}`,
	);
};

const forecastTab = async (page, level, number) => {
	say(`\n  GET /levels/${level}/units/${number}/forecasts`);
	await page.goto(`${address}/levels/${level}/units/${number}/forecasts`);
	await settle(page);
};

const itemsField = (page) => page.getByLabel(/^Number of /).first();

// The address of each forecast in the pages from before they moved to GraphQL.
const FORMER_ADDRESS = {
	ManualForecast: /\/forecast\/manual\//i,
	NewItemForecast: /\/forecast\/itemprediction\//i,
	Backtest: /\/forecast\/backtest\//i,
	RealityCheck: /\/forecast\/reality-check\//i,
};

const asksFor = (request, operation) =>
	nameOf(request) === operation ||
	FORMER_ADDRESS[operation].test(new URL(request.url()).pathname);

const WAYS_TO_FAIL = {
	"the connection is lost": (route) => route.abort("connectionfailed"),
	"the server answers 500": (route) =>
		route.fulfill({ status: 500, body: "Internal Server Error" }),
	"the server refuses": (route) =>
		route.request().url().endsWith("/graphql")
			? route.fulfill({
					json: {
						errors: [
							{
								message: "You are not allowed to read this unit.",
								extensions: { code: "not-allowed" },
							},
						],
					},
				})
			: route.fulfill({
					status: 404,
					contentType: "application/problem+json",
					body: JSON.stringify({ title: "Not Found", status: 404 }),
				}),
};

const messagesOn = async (page) => {
	const alerts = await page.getByRole("alert").allInnerTexts();
	return alerts.length === 0
		? "none"
		: alerts.map((text) => text.replaceAll("\n", " ")).join(" / ");
};

const linesOn = async (page) =>
	(await page.locator("body").innerText())
		.split("\n")
		.map((line) => line.trim())
		.filter((line) => line !== "");

/** From the heading "Team Forecast" on: the forms and the results, without the frame of the page. */
const forecastsOn = async (page) => {
	const lines = await linesOn(page);
	return lines.slice(Math.max(0, lines.indexOf("Team Forecast"))).join(" | ");
};

const outcome = (name, text) => say(`OUTCOME ${JSON.stringify({ name, text })}`);

const picker = (page, label, index = 0) =>
	page.getByRole("group", { name: label }).nth(index);

const typeDay = async (page, label, day, index = 0) => {
	await picker(page, label, index)
		.getByRole("spinbutton", { name: "Month" })
		.click();
	await page.keyboard.type(day.replaceAll("/", ""));
};

const manual = async (page, items) => {
	await itemsField(page).fill(String(items));
};

const newItems = async (page, type) => {
	const field = page.getByRole("combobox", { name: "New Work Item Type" });
	await field.fill(type);
	await field.press("Enter");
};

const realityCheck = async (page) => {
	await page.getByRole("button", { name: "Run reality check" }).click();
};

// The manual forecast has a switch of the same name; the one of the backtest and the reality check comes after it.
const switchTheFilterOfTheCheck = (page) =>
	page.getByRole("switch", { name: /^Use filtered/ }).last().click();

const closeDialog = async (page) => {
	await page.keyboard.press("Escape");
	await page.waitForTimeout(500);
};

const dialogText = async (page) => {
	const dialog = page.getByRole("dialog");
	if ((await dialog.count()) === 0) {
		say("      (no dialog)");
		return;
	}
	say(
		`      dialog: ${(await dialog.first().innerText()).replaceAll("\n", " | ").slice(0, 700)}`,
	);
};

const dayIn = (days) => {
	const then = new Date(Date.now() + days * 86400000);
	const two = (value) => String(value).padStart(2, "0");
	return `${two(then.getMonth() + 1)}/${two(then.getDate())}/${then.getFullYear()}`;
};

const stepsOf = (page) => ({
	ManualForecast: [() => manual(page, 11), () => manual(page, 77)],
	NewItemForecast: [
		() => newItems(page, "User Story"),
		() => newItems(page, "Bug"),
	],
	Backtest: [
		() => page.getByLabel("Historical Window (Days)").fill("40"),
		() => page.getByLabel("Historical Window (Days)").fill("80"),
	],
	RealityCheck: [
		() => realityCheck(page),
		async () => {
			await closeDialog(page);
			await realityCheck(page);
		},
	],
});

/** What a person reads: the figures and headings of one kind of result. The backtest is the only one with a tab of its own. */
const RESULT_OF = {
	ManualForecast: /When will \d+ [^|]*\|[^|]*\|[^|]*\|[^|]*\|[^|]*/,
	NewItemForecast: /How many (?!Work Items need)[^|]*\|.*?(?=\| Forecast Backtesting)/,
	Backtest: /Backtest Results .*?Actual Throughput: \| [^|]*/,
};

const fromWhereTheyDiffer = (good, failed) => {
	let at = 0;
	while (at < good.length && good[at] === failed[at]) {
		at++;
	}
	const from = Math.max(0, at - 60);
	return `before "${good.slice(from, at + 120)}", after "${failed.slice(from, at + 120)}"`;
};

const outcomesOfFailures = async () => {
	for (const operation of FORECASTS) {
		for (const [way, fail] of Object.entries(WAYS_TO_FAIL)) {
			const page = await open("UTC", undefined, false);
			let failing = false;
			await page.route(/\/api\//, (route) =>
				failing && asksFor(route.request(), operation)
					? fail(route)
					: route.fallback(),
			);
			await page.goto(`${address}/levels/1/units/${details.unit}/forecasts`);
			await settle(page);
			const [succeed, thenFail] = stepsOf(page)[operation];
			await succeed();
			await settle(page);
			const name = `${operation}, ${way}`;
			if (operation === "RealityCheck") {
				const dialog = page.getByRole("dialog");
				const good = await dialog.first().innerText();
				failing = true;
				await thenFail();
				await settle(page);
				const failed = await dialog.first().innerText();
				outcome(`${name}: the dialog`, failed.replaceAll("\n", " | "));
				outcome(
					`${name}: does the dialog still show the check that succeeded`,
					failed.includes(good) ? "yes" : "no",
				);
			} else {
				const result = async () =>
					RESULT_OF[operation].exec(await forecastsOn(page))?.[0] ??
					"(no result found on the page)";
				const good = await result();
				failing = true;
				await thenFail();
				await settle(page);
				const failed = await result();
				outcome(`${name}: message`, await messagesOn(page));
				outcome(
					`${name}: heading of the result shown`,
					failed.split("|")[0].trim(),
				);
				outcome(
					`${name}: the last result is still there, heading and figures alike`,
					good !== "(no result found on the page)" && failed === good
						? "yes"
						: `no, from here on: ${fromWhereTheyDiffer(good, failed)}`,
				);
			}
			await page.context().close();
		}
	}
};

const outcomesOfRefusedDates = async () => {
	const ways = {
		"the start is 5 days ago": (page) =>
			typeDay(page, "Backtest Start Date", dayIn(-5)),
		"the end is 5 days after the start": (page) =>
			typeDay(page, "Backtest End Date", dayIn(-25)),
		"the history ends after the start": async (page) => {
			await page.getByRole("button", { name: "Date Range" }).click();
			await typeDay(page, "Historical End Date", dayIn(-20));
		},
		"the history starts after it ends": async (page) => {
			await page.getByRole("button", { name: "Date Range" }).click();
			await typeDay(page, "Historical End Date", dayIn(-60));
			await typeDay(page, "Historical Start Date", dayIn(-50));
		},
	};
	for (const [way, choose] of Object.entries(ways)) {
		const page = await open("UTC", undefined, false);
		await page.goto(`${address}/levels/1/units/${details.unit}/forecasts`);
		await settle(page);
		// Without a historical window the form is not complete, and the page asks for nothing.
		if (!way.startsWith("the history")) {
			await page.getByLabel("Historical Window (Days)").fill("40");
			await settle(page);
		}
		await choose(page);
		await settle(page);
		outcome(`backtest, ${way}: message`, await messagesOn(page));
		const marked = await page
			.getByRole("group", { name: /^(Backtest|Historical) / })
			.evaluateAll((fields) =>
				fields
					.filter((field) =>
						field.querySelector('[aria-invalid="true"]') ||
						field.getAttribute("aria-invalid") === "true" ||
						field.closest(".Mui-error"),
					)
					.map((field) => field.getAttribute("aria-label") ?? field.textContent),
			);
		outcome(
			`backtest, ${way}: date fields marked as wrong`,
			`${marked.length}`,
		);
		outcome(
			`backtest, ${way}: is the result of the earlier, fitting dates still shown`,
			(await forecastsOn(page)).includes("Backtest Results") ? "yes" : "no",
		);
		await page.context().close();
	}
};

const outcomesWithoutHistory = async () => {
	const page = await open("UTC", undefined, false);
	await page.goto(`${address}/levels/1/units/${details.noHistory}/forecasts`);
	await settle(page);
	await manual(page, 20);
	await settle(page);
	outcome("no history, 20 remaining items", await forecastsOn(page));
	outcome("no history, 20 remaining items: message", await messagesOn(page));
	await typeDay(page, "Target Date", dayIn(30));
	await settle(page);
	outcome("no history, a target date as well", await forecastsOn(page));
	await newItems(page, "User Story");
	await settle(page);
	outcome("no history, a new item forecast as well", await forecastsOn(page));
	await page.getByLabel("Historical Window (Days)").fill("40");
	await settle(page);
	outcome("no history, a backtest as well", await forecastsOn(page));
	outcome("no history, everything asked: message", await messagesOn(page));
	await realityCheck(page);
	await settle(page);
	outcome(
		"no history, the reality check",
		(await page.getByRole("dialog").first().innerText()).replaceAll("\n", " | "),
	);
	await page.context().close();
};

const scenarios = {
	async outcomes() {
		await outcomesOfFailures();
		await outcomesOfRefusedDates();
		await outcomesWithoutHistory();
	},

	async features() {
		for (const number of details.units) {
			const page = await open("UTC", undefined, false);
			await page.goto(`${address}/levels/2/units/${number}/features`);
			await settle(page);
			const days = (await page.locator("body").innerText()).match(
				/\d{1,2}\/\d{1,2}\/\d{4}/g,
			);
			const lines = await linesOn(page);
			say(
				`      page of level 2, number ${number}: ${lines.find((line) => line.startsWith("Last Updated")) ?? "no time of an update"}; ${days?.length ?? 0} days shown, the first ones ${days?.slice(0, 6).join(", ") ?? "none"}`,
			);
			await page.context().close();
		}
	},

	async "late-check"() {
		say(
			"\n== A reality check with the filter is held back for 8 seconds; meanwhile the filter is switched off and the check is run again",
		);
		const page = await open();
		let held = 0;
		await page.route(/\/api\/graphql$/, async (route) => {
			if (nameOf(route.request()) === "RealityCheck" && held++ === 0) {
				say("      (holding this request back)");
				await new Promise((done) => setTimeout(done, 8000));
				say("      (letting the held request through now)");
			}
			await route.continue();
		});
		await forecastTab(page, 1, details.unit);
		await realityCheck(page);
		await page.waitForTimeout(1500);
		await closeDialog(page);
		say('    switch "Use filtered Throughput" off and run the check again');
		await switchTheFilterOfTheCheck(page);
		await realityCheck(page);
		await page.waitForTimeout(3000);
		say("    while the first answer is still held:");
		await dialogText(page);
		await page.waitForTimeout(6000);
		await settle(page);
		say("    after the held answer arrived:");
		await dialogText(page);
		await closeDialog(page);
		say("    for comparison, the check with the filter, run on its own:");
		await switchTheFilterOfTheCheck(page);
		await realityCheck(page);
		await settle(page);
		await dialogText(page);
		await page.context().close();
	},

	async requests() {
		const midnight = new Date();
		midnight.setHours(23, 50, 0, 0);
		for (const [zone, clock] of [
			["UTC"],
			["America/Los_Angeles"],
			["Pacific/Auckland"],
			["America/Los_Angeles", midnight.toISOString()],
			["Europe/Zurich", "2027-03-27T23:30:00+01:00"],
		]) {
			say(
				`\n== Browser time zone ${zone}${clock ? `, clock held at ${clock}` : ""}`,
			);
			const page = await open(zone, clock);
			await forecastTab(page, 1, details.unit);
			await shown(page, "as it opens");
			say(
				`    type 20 remaining items and the target day ${dayIn(150)} (month/day/year)`,
			);
			await manual(page, 20);
			await typeDay(page, "Target Date", dayIn(150));
			await settle(page);
			say("    add the work item type User Story");
			await newItems(page, "User Story");
			await settle(page);
			await shown(page, "after both forecasts");
			say("    Run reality check");
			await realityCheck(page);
			await settle(page);
			await dialogText(page);
			await closeDialog(page);
			await page.context().close();
		}
	},

	async late() {
		for (const operation of FORECASTS) {
			say(`\n== The first ${operation} answer is held back for 8 seconds`);
			const page = await open();
			let held = 0;
			let holding = false;
			await page.route(/\/api\/graphql$/, async (route) => {
				if (holding && nameOf(route.request()) === operation && held++ === 0) {
					say("      (holding this request back)");
					await new Promise((done) => setTimeout(done, 8000));
					say("      (letting the held request through now)");
				}
				await route.continue();
			});
			await forecastTab(page, 1, details.unit);
			if (operation === "NewItemForecast") {
				await newItems(page, "User Story");
				await settle(page);
			}
			holding = true;
			const first = {
				ManualForecast: () => manual(page, 11),
				NewItemForecast: () => newItems(page, "Bug"),
				Backtest: () =>
					page.getByLabel("Historical Window (Days)").fill("40"),
				RealityCheck: () => realityCheck(page),
			};
			const second = {
				ManualForecast: () => manual(page, 77),
				NewItemForecast: () =>
					typeDay(page, "Target Date", dayIn(90), 1),
				Backtest: () =>
					page.getByLabel("Historical Window (Days)").fill("80"),
				RealityCheck: async () => {
					await closeDialog(page);
					await realityCheck(page);
				},
			};
			say("    change the input a first time");
			await first[operation]();
			await page.waitForTimeout(2000);
			say("    change the input a second time");
			await second[operation]();
			await page.waitForTimeout(3000);
			await shown(page, "while the first answer is still held");
			await page.waitForTimeout(6000);
			await settle(page);
			await shown(page, "after the held answer arrived");
			if (operation === "RealityCheck") {
				await dialogText(page);
			}
			await page.context().close();
		}
	},

	async failures() {
		for (const operation of FORECASTS) {
			for (const [way, fail] of Object.entries(WAYS_TO_FAIL)) {
				say(`\n== ${operation}: it succeeds once, then ${way}`);
				const page = await open();
				let failing = false;
				await page.route(/\/api\/graphql$/, (route) =>
					failing && nameOf(route.request()) === operation
						? fail(route)
						: route.continue(),
				);
				await forecastTab(page, 1, details.unit);
				const steps = stepsOf(page);
				await steps[operation][0]();
				await settle(page);
				await shown(page, "after the success");
				failing = true;
				say("    change the input, the request now fails");
				await steps[operation][1]();
				await settle(page);
				await shown(page, "after the failure");
				if (operation === "RealityCheck") {
					await dialogText(page);
				}
				await page.context().close();
			}
		}
	},

	async readers() {
		for (const [level, number] of details.units) {
			const page = await open();
			await forecastTab(page, level, number);
			const tabs = await page.getByRole("tab").allInnerTexts();
			say(`    tabs: ${tabs.join(", ") || "none"}`);
			const body = await page.locator("body").innerText();
			say(`    page text: ${body.replaceAll("\n", " | ").slice(0, 900)}`);
			if ((await itemsField(page).count()) > 0) {
				await manual(page, 20);
				await settle(page);
				await shown(page, "after typing 20 remaining items");
				await realityCheck(page);
				await settle(page);
				await dialogText(page);
			}
			await page.context().close();
		}
	},

	async update() {
		const page = await open();
		page.on("response", async (response) => {
			const request = response.request();
			if (
				request.url().endsWith("/graphql") &&
				nameOf(request) === "UpdateForecasts"
			) {
				say(
					`      answered ${response.status()} ${await response.text()}`,
				);
			}
		});
		await forecastTab(page, details.level, details.unit);
		say("    change the Feature WIP limit in the quick settings and save it");
		await page
			.getByRole("button", { name: /^Feature WIP:/ })
			.first()
			.click();
		const dialog = page.getByRole("dialog");
		const field = dialog.getByRole("spinbutton").first();
		await field.fill(String(Number((await field.inputValue()) || 0) + 1));
		await field.press("Enter");
		await settle(page);
		await shown(page, "after saving");
	},
};

await scenarios[scenario]();
await browser.close();
