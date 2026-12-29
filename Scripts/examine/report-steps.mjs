// What the browser halves of the examine commands about reports do in the same way: where the keyboard is, reading a Then &
// Now report, picking several reports, and following an export until the browser is asked to print.
import { goTo, oneLine, say } from "./report-screen.mjs";

export const focusOf = (page) =>
	page.evaluate(() => {
		const at = document.activeElement;
		if (!at || at === document.body) return "nowhere (the page itself)";
		const name =
			at.getAttribute("aria-label") ??
			at.closest("label")?.innerText.trim() ??
			at.innerText?.trim().split("\n")[0];
		return `${at.type === "checkbox" ? "the box" : at.tagName === "BUTTON" ? "the button" : `a ${at.tagName.toLowerCase()}`} "${name}"`;
	});

export const linesOf = (text) =>
	text.split("\n").map((line) => line.trim()).filter((line) => line && !/Produced \d/.test(line));

/** What the page says beside its content: the messages at its edge and any dialog, each with its buttons. */
export const messagesOf = (page) =>
	page.evaluate(() =>
		[...document.querySelectorAll('.MuiSnackbar-root, [role="dialog"]')]
			.filter((element) => element.checkVisibility())
			.map((element) => element.innerText.trim().replace(/\s*\n\s*/g, " / ")));

/** Prints a Then & Now report as the page shows it, or only the section named. */
export const readThenAndNow = async (page, { only } = {}) => {
	const shown = await page.locator("main").first().evaluate((main) => ({
		summary: main.querySelector("[data-report-summary]")?.innerText ?? "",
		panels: [...main.querySelectorAll("section[aria-labelledby]")].map((panel) => panel.innerText),
	}));
	if (!shown.summary) {
		say(`    the page shows: ${oneLine(await page.locator("main").first().innerText())}`);
		return;
	}
	if (!only) say(`      ${oneLine(shown.summary)}`);
	for (const panel of shown.panels) {
		if (!only || oneLine(panel).startsWith(only)) say(`      ${oneLine(panel)}`);
	}
};

/** Follows an export until the browser is asked to print or a message comes; compares what it was given with the print page. */
export const waitForTheExport = async (page, printPageText) => {
	const start = Date.now();
	let seen = "";
	let prints = 0;
	let messages = [];
	while (Date.now() - start < 45000 && !prints && !messages.length) {
		const look = await page.evaluate(() => {
			const busy = [...document.querySelectorAll("button")].find((one) => /Export PDF/.test(one.innerText));
			return busy?.getAttribute("aria-disabled") === "true" && busy.querySelector('[role="progressbar"]') ? "the Export PDF button shows a spinner" : "";
		});
		if (look && look !== seen) say(`      after ${((Date.now() - start) / 1000).toFixed(0)} s: ${look}`);
		seen = look || seen;
		await page.waitForTimeout(100);
		prints = await page.evaluate(() => globalThis.__prints ?? 0);
		messages = await messagesOf(page);
	}
	say(`      after ${((Date.now() - start) / 1000).toFixed(0)} s: the browser was asked to print ${prints} time(s); messages on the page: ${messages.length ? messages.join(" || ") : "none"}`);
	if (!prints) return;
	const frame = page.locator('iframe[title="Report PDF"]');
	const text = await frame.evaluate((element) => element.contentDocument.body.innerText);
	if (printPageText) {
		const [onFrame, onPage] = [linesOf(text), linesOf(printPageText)];
		const differing = [...onFrame.filter((line) => !onPage.includes(line)), ...onPage.filter((line) => !onFrame.includes(line))];
		say(`      lines that differ between what was given to the print dialog (${onFrame.length} lines) and the print page the PDF above was made from (${onPage.length} lines): ${differing.length ? differing.join(" / ") : "none"}`);
	} else {
		say(`      given to the print dialog: ${oneLine(text)}`);
	}
	await frame.evaluate((element) => element.contentWindow.dispatchEvent(new Event("afterprint")));
	await page.waitForTimeout(300);
};

export const pressInTheMessage = async (page, { button }) => {
	await page.evaluate(() => {
		globalThis.__prints = 0;
	});
	await page.locator('.MuiSnackbar-root, [role="dialog"]').getByRole("button", { name: button }).last().click();
	await page.waitForTimeout(200);
};

export const tabTo = async (page, { name }) => {
	let times = 0;
	while (times < 80 && !(await focusOf(page)).endsWith(`"${name}"`)) {
		await page.keyboard.press("Tab");
		times++;
	}
	say(`    pressed the Tab key ${times} times; the keyboard is on ${await focusOf(page)}`);
};

export const pickReports = async (page, { names }) => {
	await goTo(page, "/reports");
	for (const name of names) {
		await page
			.getByRole("row")
			.filter({ has: page.getByRole("link", { name, exact: true }) })
			.getByRole("checkbox")
			.check();
	}
};
