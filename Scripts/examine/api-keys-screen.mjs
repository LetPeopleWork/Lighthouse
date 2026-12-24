// Opens the API keys page of a running Lighthouse in a real browser and prints what a person sees there.
// Started by api-keys-show.py, which signs the browser in with an API key.
// Usage: node api-keys-screen.mjs <repository> <address>, with the key in the variable EXAMINE_KEY
import { createRequire } from "node:module";

const [repository, address] = process.argv.slice(2);
const require = createRequire(
	`${repository}/Lighthouse.EndToEndTests/package.json`,
);
const { chromium } = require("@playwright/test");
const say = (text) => console.log(text);

const browser = await chromium.launch();
try {
	const context = await browser.newContext({
		viewport: { width: 1920, height: 1080 },
		extraHTTPHeaders: { "X-Api-Key": process.env.EXAMINE_KEY },
	});
	const page = await context.newPage();
	const table = page.getByRole("table");

	const showTable = async (when) => {
		await table.waitFor({ timeout: 20000 });
		say(`${when}:`);
		for (const row of await table.getByRole("row").all()) {
			const cells = await row
				.locator("th, td")
				.evaluateAll((all) => all.map((cell) => cell.innerText.trim()));
			say(`  | ${cells.join(" | ")} |`);
		}
	};

	await page.goto(`${address}/settings/access/api-keys`);
	await showTable("The list as the browser draws it, before a key is created");

	await page.getByRole("button", { name: "New API Key" }).click();
	const dialog = page.getByRole("dialog");
	await page.getByTestId("api-key-name-input").fill("made on the page");
	await page.getByTestId("create-api-key-submit-button").click();
	const shown = page.getByTestId("created-api-key-value");
	await shown.waitFor();
	const key = (await shown.innerText()).trim();
	const secret = key.slice(20);
	say(
		`The dialog shows the new key once: ${key.slice(0, 11)}... (${key.length} characters)`,
	);

	const answersWithTheSecret = [];
	page.on("response", async (answer) => {
		const body = await answer.text().catch(() => "");
		if (body.includes(secret)) {
			answersWithTheSecret.push(answer.url());
		}
	});
	const lookForTheSecret = async () => {
		await page.waitForLoadState("networkidle");
		const inPage = (await page.content()).includes(secret);
		const inStorage = await page.evaluate(
			(text) =>
				JSON.stringify({ ...localStorage, ...sessionStorage }).includes(text),
			secret,
		);
		say(
			`  secret in the page: ${inPage}; kept in the browser: ${inStorage}; in answers of the server since the dialog: ${answersWithTheSecret.length}`,
		);
	};

	await page.getByTestId("api-key-done-button").click();
	await dialog.waitFor({ state: "hidden" });
	await page.getByRole("cell", { name: "made on the page", exact: true }).waitFor();
	await showTable("After the dialog is closed");
	await lookForTheSecret();

	await page.reload();
	await showTable("After the page is loaded again");
	await lookForTheSecret();

	await page.setViewportSize({ width: 390, height: 844 });
	await page.reload();
	await showTable("On a screen 390 pixels wide");
	const reach = await table.evaluate((element) => {
		const box = element.parentElement;
		return {
			table: element.scrollWidth,
			box: box.clientWidth,
			scrolls: getComputedStyle(box).overflowX,
		};
	});
	say(
		`  the table is ${reach.table} pixels wide in a box of ${reach.box}, which scrolls sideways: ${reach.scrolls}`,
	);

	await page.setViewportSize({ width: 1920, height: 1080 });
	const listAddress = /\/api\/[^/]+\/apikeys$/;
	const showPanel = async (when) => {
		const panel = page.getByTestId("api-keys-panel");
		await panel.waitFor({ timeout: 20000 });
		const text = (await panel.innerText()).trim().replace(/\s+/g, " ");
		const spinners = await panel.getByRole("progressbar").count();
		say(
			`${when}: tables ${await panel.getByRole("table").count()}, spinners ${spinners}, text "${text}"`,
		);
	};
	await page.route(listAddress, () => {});
	await page.reload();
	await page.waitForTimeout(3000);
	await showPanel("While the list is still on its way");
	await page.unroute(listAddress);
	await page.route(listAddress, (request) => request.fulfill({ status: 500 }));
	await page.reload();
	await page.waitForTimeout(3000);
	await showPanel("When the list cannot be loaded");
} finally {
	await browser.close();
}
