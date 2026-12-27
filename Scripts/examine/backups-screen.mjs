// Restores backups on the Database page of a running Lighthouse in a real browser and prints what a person sees there.
// Started by backups-show.py, which makes the files and gives them, with the passwords, in EXAMINE_DETAILS.
// Usage: node backups-screen.mjs <repository> <address> <scenario>
import { createRequire } from "node:module";

const [repository, address] = process.argv.slice(2);
const { password, wrong, files, page: pagePath } = JSON.parse(
	process.env.EXAMINE_DETAILS,
);
const require = createRequire(
	`${repository}/Lighthouse.EndToEndTests/package.json`,
);
const { chromium } = require("@playwright/test");
const say = (text) => console.log(text);
const oneLine = (text) => text.trim().replace(/\s+/g, " ");

const browser = await chromium.launch();
try {
	const page = await browser.newPage({
		viewport: { width: 1920, height: 1080 },
	});
	// Otherwise the notice about a newer release lies over the page.
	await page.route("**/version/hasupdate", (route) =>
		route.fulfill({ json: false }),
	);
	const dialog = page.getByRole("dialog");
	const restoreButton = page.getByTestId("restore-button");
	const confirmations = [];
	page.on("request", (request) => {
		if (request.method() === "POST" && request.url().endsWith("/restore")) {
			const body = request.postDataBuffer()?.toString("latin1") ?? "";
			confirmations.push(
				["restoreUnverifiableBackup", "removeUnreadableCredentials"].filter(
					(name) => body.includes(`name="${name}"`),
				),
			);
		}
	});

	const read = async (path) =>
		(await page.request.get(`${address}/api/latest/${path}`)).json();
	const showData = async () => {
		const units = [];
		for (const level of [1, 2, 3]) {
			const answer = await read(`levels/${level}/units`);
			units.push(...(Array.isArray(answer) ? answer : []));
		}
		const connections = await read("worktrackingsystemconnections");
		const names = (all) => JSON.stringify(all.map((each) => each.name));
		say(`  data: units ${names(units)}, Connections ${names(connections)}`);
	};

	const showPage = async (when) => {
		const alerts = await page.getByRole("alert").allInnerTexts();
		say(`  ${when}: messages ${JSON.stringify(alerts.map(oneLine))}`);
		if (await dialog.isVisible()) {
			const title = await dialog.getByRole("heading").first().innerText();
			const texts = await dialog.locator("p").allInnerTexts();
			const buttons = await dialog.getByRole("button").allInnerTexts();
			say(`    dialog ${JSON.stringify(title)}`);
			say(`    texts ${JSON.stringify(texts.map(oneLine))}`);
			say(`    buttons ${JSON.stringify(buttons.map(oneLine))}`);
		} else {
			say("    no dialog");
		}
	};

	const open = async () => {
		// Lighthouse refuses database operations while it updates itself after a change; a person then opens the page again.
		for (let attempt = 0; attempt < 30; attempt++) {
			await page.goto(`${address}${pagePath}`);
			await page.getByTestId("database-provider").waitFor({ timeout: 20000 });
			if (await page.getByTestId("restore-password").isEnabled()) {
				return;
			}
			await page.waitForTimeout(2000);
		}
		throw new Error("the page refused database operations for a minute");
	};
	const choose = async (file, typed) => {
		await page.getByTestId("restore-file-input").setInputFiles(files[file]);
		await page.getByTestId("restore-password").fill(typed);
	};
	const answered = () =>
		page.waitForResponse(
			(answer) =>
				answer.request().method() === "POST" &&
				answer.url().endsWith("/restore"),
			{ timeout: 120000 },
		);
	const press = async (button) => {
		const answer = answered();
		await button.click();
		await answer;
		// The page reads the status once more after the answer, and only then is it at rest.
		await page.waitForLoadState("networkidle");
		await page.waitForTimeout(500);
	};

	const looksOf = (button) =>
		button.evaluate((element) => ({
			spinner: element.querySelector('[role="progressbar"]') !== null,
			disabled: element.disabled,
		}));
	const holdTheNextRestore = async () => {
		let release;
		const held = new Promise((resolve) => {
			release = resolve;
		});
		await page.route(
			"**/database-management/restore",
			async (route) => {
				await held;
				await route.continue();
			},
			{ times: 1 },
		);
		return release;
	};
	const tryToClose = async () => {
		const cancel = dialog.getByRole("button", { name: "Cancel" });
		say(`    Cancel can be pressed: ${await cancel.isEnabled()}`);
		await cancel.click({ force: true, timeout: 2000 }).catch(() => {});
		await page.waitForTimeout(400);
		say(`    dialog open after a click on Cancel: ${await dialog.isVisible()}`);
		await page.keyboard.press("Escape");
		await page.waitForTimeout(400);
		say(`    dialog open after Escape: ${await dialog.isVisible()}`);
		await page.mouse.click(20, 500);
		await page.waitForTimeout(400);
		say(`    dialog open after a click outside: ${await dialog.isVisible()}`);
	};

	const pressAndHold = async (button, name) => {
		const release = await holdTheNextRestore();
		const answer = answered();
		await button.click();
		await page.waitForTimeout(600);
		const { spinner, disabled } = await looksOf(button);
		say(
			`  while the answer is held back, ${name}: spinner ${spinner}, disabled ${disabled}`,
		);
		if (await dialog.isVisible()) {
			await tryToClose();
		}
		release();
		await answer;
		await page.waitForLoadState("networkidle");
		await page.waitForTimeout(500);
	};

	const confirm = (name) => dialog.getByRole("button", { name, exact: true });

	await open();
	await showData();

	say("\nA new backup with a wrong password, then a changed and a newer one with the right password");
	for (const [file, typed] of [
		["new", wrong],
		["changed", password],
		["newer", password],
	]) {
		await choose(file, typed);
		await press(restoreButton);
		await showPage(file);
	}
	await showData();

	say("\nThe unchanged new backup with the right password, with its answer held back for a moment");
	await choose("new", password);
	await pressAndHold(restoreButton, "the Restore Backup button");
	await showPage("afterwards");
	await showData();

	const removed = (await read("levels/1/units"))[0];
	await page.request.delete(`${address}/api/latest/teams/${removed.id}`);
	say(
		`\nThe unit ${JSON.stringify(removed.name)} is removed, so the data differs from every backup`,
	);
	await showData();

	say("\nA backup of the earlier version, with the right password");
	await open();
	for (const [how, close] of [
		["Cancel", () => confirm("Cancel").click()],
		["Escape", () => page.keyboard.press("Escape")],
		["a click outside", () => page.mouse.click(20, 500)],
	]) {
		await choose("old", password);
		await press(restoreButton);
		await showPage("first answer");
		await showData();
		await close();
		await dialog.waitFor({ state: "hidden", timeout: 5000 });
		say(`  closed with ${how}; the password is still filled in: ${(await page.getByTestId("restore-password").inputValue()) !== ""}`);
		await showData();
	}

	say("\nThe same, and Restore anyway, with its answer held back for a moment");
	await choose("old", password);
	await press(restoreButton);
	await pressAndHold(confirm("Restore anyway"), "the Restore anyway button");
	await showPage("afterwards");
	await showData();

	say("\nA backup of the earlier version whose stored credentials this installation cannot read");
	await open();
	await choose("oldWithCredentials", password);
	await press(restoreButton);
	await showPage("first answer");
	await press(confirm("Restore anyway"));
	await showPage("after Restore anyway");
	await confirm("Cancel").click();
	await dialog.waitFor({ state: "hidden", timeout: 5000 });
	say("  the second dialog is cancelled");
	await showData();
	await press(restoreButton);
	await showPage("the same file, restored again from the page");
	await press(confirm("Restore anyway"));
	await pressAndHold(
		confirm("Restore without credentials"),
		"the Restore without credentials button",
	);
	await showPage("after both are confirmed");
	await showData();

	say(`\nconfirmations sent with each restore: ${JSON.stringify(confirmations)}`);
} finally {
	await browser.close();
}
