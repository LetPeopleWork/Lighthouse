import { act, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { ForecastGrade } from "../../../models/Forecasts/ForecastGrade";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import {
	aRealityCheckAnswer,
	type EvaluableCheck,
	HORIZON_DAYS,
	LEVEL_COLUMNS,
	levelCell,
	linesReading,
	periodGroup,
	periodGroupsOf,
	periodHeaderText,
	pressRunRealityCheck,
	type RealityCheckWireAnswer,
	readingOf,
	renderTheRealityCheck,
	STANDARD_WINDOW_DAYS,
	setMatchMedia,
	tabUntilFocused,
	theDialogWithTheAnswer,
	theRealityCheckDialog,
	theTableIn,
	windowDaysOf,
	windowHeaderText,
	windowRow,
	windowRowsOf,
} from "../../../tests/RealityCheckFixture";
import { appColors } from "../../../utils/theme/colors";
import {
	CREDIT_LEAD,
	EXPLANATION_NAME,
	FULL_MONTE,
	heldUpMeans,
	LOADING,
} from "./realityCheckCopy";

/** What only the rendered check can show. The words and the grading have their own tests beside their functions. */

const terms = vi.hoisted(() => new Map<string, string>());
const usage = vi.hoisted(() => ({ report: vi.fn() }));

const RANKING =
	/\b(best|better|worse|worst|recommend(?:ed)?|optimal|winner|rank(?:ed|ing)?|most accurate|least accurate)\b/i;

const RETIRED_SENTENCES = [
	/How often each confidence level held/,
	/should be about/,
	/\bUsually\b/,
	/Anything between/,
	/held up for/,
	/The sampling window is a setting/,
	/The confidence level is not a setting/,
	/forecast runs? (?:were|was) checked/,
	/over-forecasting|under-forecasting/,
];

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => terms.get(key) ?? key,
	}),
}));

vi.mock("../../../services/UsageData/usageDataReporter", () => ({
	useUsageDataReporter: () => usage.report,
}));

const runRealityCheck = vi.fn();
const theDialogFor = (answer: RealityCheckWireAnswer) =>
	theDialogWithTheAnswer(runRealityCheck, answer);
const theTrigger = () =>
	screen.getByRole("button", { name: "Run reality check" });
// The tooltip opens a second time after a short delay of its own, which would undo an Escape pressed before it.
const theDelayedOpeningIsOver = () =>
	act(async () => {
		await vi.advanceTimersByTimeAsync(1000);
	});
const theTooltipGone = () =>
	waitFor(() => expect(screen.queryByRole("tooltip")).toBeNull());
const asComputed = (grade: ForecastGrade): string => {
	const probe = document.createElement("div");
	probe.style.backgroundColor = appColors.forecastGrade[grade];
	return probe.style.backgroundColor;
};
const follows = (earlier: Element, later: Element): boolean =>
	(earlier.compareDocumentPosition(later) &
		Node.DOCUMENT_POSITION_FOLLOWING) !==
	0;

const fourChecksOfTheWindow = (window: number, daysWithCompletedWork: number) =>
	HORIZON_DAYS.map((horizon) => ({
		window,
		horizon,
		reason: "TooFewActiveDays" as const,
		daysWithCompletedWork,
	}));

const coastalSurvey = () =>
	aRealityCheckAnswer({
		soundWindowDays: [30, 60, 90],
		determination: "SomeWindowsSound",
		unevaluatedWindowDays: [14],
		unevaluable: fourChecksOfTheWindow(14, 3),
	});

const oceanExplorersEightWeeks: EvaluableCheck = {
	window: 30,
	horizon: 56,
	at95: 31,
	at85: 36,
	at70: 40,
	at50: 48,
	actual: 42,
};

beforeEach(() => {
	vi.clearAllMocks();
	setMatchMedia(false);
	terms.clear();
	terms.set(TERMINOLOGY_KEYS.TEAM, "Team");
	terms.set(TERMINOLOGY_KEYS.WORK_ITEMS, "Work Items");
	terms.set(TERMINOLOGY_KEYS.WORK_ITEM, "Work Item");
	runRealityCheck.mockResolvedValue(aRealityCheckAnswer());
});

afterEach(() => {
	vi.useRealTimers();
	vi.restoreAllMocks();
});

describe("The button of the reality check", () => {
	it("explains itself in the instance's own words, and pressing the explanation runs nothing", async () => {
		terms.set(TERMINOLOGY_KEYS.TEAM, "Squad");
		terms.set(TERMINOLOGY_KEYS.WORK_ITEMS, "Tickets");
		renderTheRealityCheck(runRealityCheck);
		const question = screen.getByRole("button", {
			name: "What does the reality check do?",
		});

		expect(follows(question, theTrigger())).toBe(true);
		await userEvent.hover(question);
		expect(await screen.findByRole("tooltip")).toHaveTextContent(
			"Replays this Squad's recent forecasts — each recent period, forecast from several sampling windows — and compares every one with the Tickets actually completed.",
		);
		await userEvent.click(question);

		expect(screen.queryByRole("dialog")).toBeNull();
		expect(runRealityCheck).not.toHaveBeenCalled();
	});

	it("has a name the browser is allowed to report", () => {
		expect(UsageDataEventName.TeamForecastRealityCheckRun).toBe(
			"TeamForecastRealityCheckRun",
		);
	});
});

describe("The dialog of the reality check", () => {
	it("shows that it is working on every run, in one status region, and a failed run says why", async () => {
		let answer: (value: unknown) => void = () => {};
		let fail: (reason: unknown) => void = () => {};
		runRealityCheck.mockImplementation(
			() =>
				new Promise((resolve, reject) => {
					answer = resolve;
					fail = reject;
				}),
		);
		renderTheRealityCheck(runRealityCheck);
		await pressRunRealityCheck(document.body);
		const dialog = await theRealityCheckDialog();
		const status = within(dialog).getByRole("status");
		const runAgain = within(dialog).getByRole("button", { name: "Run again" });
		const focused = document.activeElement;

		expect(dialog).toContainElement(focused as HTMLElement);
		expect(within(dialog).queryAllByRole("textbox")).toHaveLength(0);
		expect(status).toHaveTextContent(LOADING);
		expect(
			within(status).getByRole("progressbar", { hidden: true }),
		).toBeInTheDocument();
		expect(runAgain).toBeDisabled();

		await act(async () => answer(aRealityCheckAnswer()));
		await within(dialog).findByRole("table");
		expect(status).toBeEmptyDOMElement();
		expect(document.activeElement).toBe(focused);

		await userEvent.click(runAgain);
		expect(status).toHaveTextContent(LOADING);
		expect(within(dialog).queryByRole("table")).toBeNull();
		await act(async () => fail(new Error("The server cannot be reached.")));
		expect(status).toBeEmptyDOMElement();
		expect(within(dialog).getByRole("alert")).toHaveTextContent(
			"The server cannot be reached.",
		);
		expect(within(dialog).queryByRole("table")).toBeNull();

		await userEvent.click(runAgain);
		await act(async () => answer(coastalSurvey()));
		expect(
			await within(dialog).findByText(
				"Backtested 12 of 16 scenarios · 48 forecasts",
			),
		).toBeInTheDocument();
		expect(usage.report).toHaveBeenCalledTimes(2);
	});

	it("closes on Escape and on its close control, gives the focus back, and asks again when opened again", async () => {
		renderTheRealityCheck(runRealityCheck);
		await pressRunRealityCheck(document.body);
		await theRealityCheckDialog();

		await userEvent.keyboard("{Escape}");
		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
		expect(theTrigger()).toHaveFocus();

		await pressRunRealityCheck(document.body);
		const dialog = await theRealityCheckDialog();
		await userEvent.click(
			within(dialog).getAllByRole("button", { name: "Close" })[0],
		);
		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
		expect(runRealityCheck).toHaveBeenCalledTimes(2);
	});

	it("takes the whole of a narrow screen and drops no check", async () => {
		setMatchMedia(true);
		const dialog = await theDialogFor(aRealityCheckAnswer());

		expect(dialog).toHaveClass("MuiDialog-paperFullScreen");
		expect(
			periodGroupsOf(theTableIn(dialog))
				.flatMap(windowRowsOf)
				.flatMap((row) => within(row).getAllByRole("cell")),
		).toHaveLength(64);
	});
});

describe("The table of the reality check", () => {
	it("is a plain table in a named region, its periods and windows in the order they were checked", async () => {
		const dialog = await theDialogFor(
			aRealityCheckAnswer({ cellOrder: (cells) => [...cells].reverse() }),
		);
		const table = theTableIn(dialog);
		const region = within(dialog).getByRole("region", {
			name: "Forecasts checked for Ocean Explorer, by forecast horizon and sampling window",
		});

		expect(region).toContainElement(table);
		expect(region).toHaveAttribute("tabindex", "0");
		expect(table.querySelector("caption")).toBeNull();
		expect(within(table).queryAllByRole("button")).toHaveLength(0);
		expect(table.querySelector("[aria-sort]")).toBeNull();
		const headers = within(table).getAllByRole("columnheader");
		expect(headers.slice(1).map(readingOf)).toEqual([
			"50th Risky",
			"70th Realistic",
			"85th Confident",
			"95th Certain",
		]);
		const periods = periodGroupsOf(table);
		expect(periods.map(periodHeaderText)).toEqual([
			expect.stringMatching(
				/^Forecast Horizon: 1 week .* 6 Work Items completed$/,
			),
			expect.stringMatching(
				/^Forecast Horizon: 2 weeks .* 11 Work Items completed$/,
			),
			expect.stringMatching(
				/^Forecast Horizon: 4 weeks .* 22 Work Items completed$/,
			),
			expect.stringMatching(
				/^Forecast Horizon: 8 weeks .* 44 Work Items completed$/,
			),
		]);
		for (const period of periods) {
			const rows = windowRowsOf(period);
			expect(rows.map(windowDaysOf)).toEqual([14, 30, 60, 90]);
			expect(rows.map(windowHeaderText)).toEqual([
				"14 days",
				"30 days, your setting",
				"60 days",
				"90 days",
			]);
		}
	});

	it("calls no window the unit's own when its setting was not tested, and says so in the instance's words", async () => {
		terms.set(TERMINOLOGY_KEYS.TEAM, "Squad");
		const dialog = await theDialogFor(
			aRealityCheckAnswer({ currentSettingWasTested: false }),
		);

		expect(theTableIn(dialog)).not.toHaveTextContent("your setting");
		expect(
			within(dialog).getByText(
				"Your Squad forecasts from fixed dates: sampling window not tested",
			),
		).toBeInTheDocument();
	});

	it("grades each cell by its colour, names it by how it compared, and keeps what could not be checked apart", async () => {
		const answer = aRealityCheckAnswer({
			checks: [oceanExplorersEightWeeks],
			unevaluable: [
				{
					window: 14,
					horizon: 7,
					reason: "TooFewActiveDays",
					daysWithCompletedWork: 3,
				},
			],
		});
		const leftOut = answer.cells.find(
			(cell) => cell.samplingWindowDays === 60 && cell.horizonDays === 56,
		);
		leftOut?.levelOutcomes?.splice(0, 1);
		const dialog = await theDialogFor(answer);
		const table = theTableIn(dialog);
		const graded = windowRow(periodGroup(table, 56), 30);
		const cells = LEVEL_COLUMNS.map((level) => levelCell(graded, level));

		expect(cells.map(readingOf)).toEqual(["✗ 48", "✓ 40", "✓ 36", "✓ 31"]);
		expect(cells.map((cell) => getComputedStyle(cell).backgroundColor)).toEqual(
			(
				["NotHeld10To25", "HeldWithin10", "Held10To25", "HeldOver25"] as const
			).map(asComputed),
		);
		expect(cells[1]).toHaveAccessibleName(
			"Closed 2 Work Items more (42) than forecasted (40). Forecast off by +5%",
		);
		for (const cell of cells) {
			expect(cell).toHaveAttribute("tabindex", "0");
		}

		const notChecked = levelCell(windowRow(periodGroup(table, 56), 60), 50);
		expect(readingOf(notChecked)).toBe("—");
		expect(notChecked).toHaveAccessibleName(
			"Not checked at this confidence level.",
		);
		expect(notChecked).toHaveAttribute("tabindex", "0");

		const unrun = within(windowRow(periodGroup(table, 7), 14)).getAllByRole(
			"cell",
		);
		expect(unrun).toHaveLength(1);
		expect(unrun[0]).toHaveAttribute("colspan", "4");
		expect(readingOf(unrun[0])).toBe(
			"Not enough history in this window to check: 3 days with completed Work Items, 5 needed.",
		);
		expect(unrun[0]).not.toHaveAttribute("tabindex");
		expect(unrun[0]).toHaveStyle({ fontStyle: "italic" });
	});

	it("shows a cell's words on focus and on hover, and Escape closes the words before the dialog", async () => {
		const dialog = await theDialogFor(aRealityCheckAnswer());
		const cell = levelCell(
			windowRow(periodGroup(theTableIn(dialog), 7), 14),
			50,
		);
		const words = cell.getAttribute("aria-label") ?? "no words";
		vi.useFakeTimers({ shouldAdvanceTime: true });

		await tabUntilFocused(cell);
		expect(await screen.findByRole("tooltip")).toHaveTextContent(words);
		await theDelayedOpeningIsOver();
		await userEvent.keyboard("{Escape}");
		await theTooltipGone();
		expect(cell).toHaveFocus();

		// Onto a cell that is not in focus: its words open on hover, and Escape closes them first as well.
		cell.blur();
		await theTooltipGone();
		const other = levelCell(
			windowRow(periodGroup(theTableIn(dialog), 7), 14),
			70,
		);
		await userEvent.hover(other);
		expect(await screen.findByRole("tooltip")).toHaveTextContent(
			other.getAttribute("aria-label") ?? "no words",
		);
		await theDelayedOpeningIsOver();
		await userEvent.keyboard("{Escape}");
		await theTooltipGone();
		expect(screen.getByRole("dialog")).toBeInTheDocument();
		await userEvent.unhover(other);
		await userEvent.keyboard("{Escape}");
		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
	});

	it("explains its colours in two titled rows, held before missed", async () => {
		const dialog = await theDialogFor(aRealityCheckAnswer());
		const lists = within(dialog).getAllByRole("list");
		const rows = lists.map((list) => ({
			title: readingOf(list.previousElementSibling as Element),
			bands: within(list)
				.getAllByRole("listitem")
				.map((item) => [
					readingOf(item),
					getComputedStyle(item.firstElementChild as Element).backgroundColor,
				]),
		}));
		const bands = (grades: readonly ForecastGrade[]) =>
			["within 10%", "10–25% off", "more than 25% off"].map((label, index) => [
				label,
				asComputed(grades[index]),
			]);

		expect(rows).toEqual([
			{
				title: "Forecast held",
				bands: bands(["HeldWithin10", "Held10To25", "HeldOver25"]),
			},
			{
				title: "Forecast missed",
				bands: bands(["NotHeldWithin10", "NotHeld10To25", "NotHeldOver25"]),
			},
		]);
	});
});

describe("The summary above the table", () => {
	const theBars = (dialog: HTMLElement) =>
		within(dialog)
			.getAllByRole("img")
			.filter((image) =>
				/^\d{2}th /.test(image.getAttribute("aria-label") ?? ""),
			);
	const barValue = (bar: HTMLElement) =>
		bar.querySelector(".MuiLinearProgress-root")?.getAttribute("aria-valuenow");

	it("is a headline, a badge and one bar per level in ascending order, each with a tick at the rate it should hold at", async () => {
		const answer = aRealityCheckAnswer({
			heldCounts: { 50: 12, 70: 14, 85: 15, 95: 16 },
		});
		answer.levelCoverage.reverse();
		const dialog = await theDialogFor(answer);
		const bars = theBars(dialog);

		expect(
			within(dialog).getByText("Backtested 16 scenarios · 64 forecasts"),
		).toBeInTheDocument();
		expect(
			bars.map((bar) => bar.getAttribute("aria-label")?.slice(0, 4)),
		).toEqual(["50th", "70th", "85th", "95th"]);
		expect(bars.map(barValue)).toEqual(["75", "88", "94", "100"]);
		["50%", "70%", "85%", "95%"].forEach((left, index) => {
			expect(bars[index].lastElementChild).toHaveStyle({ left });
		});
		expect(bars[1]).toHaveAccessibleName(
			"70th Realistic: held in 88% of checks (14 of 16), expected about 70%; 16 accurate within 10%",
		);
		expect(linesReading(dialog, "88% (14 of 16) · 16 accurate")).toHaveLength(
			1,
		);
		// Headline, badge and four rows: what a reader gets through before the table stays short.
		const above = (dialog.textContent ?? "").split("Sampling window")[0];
		expect(above.split(/\s+/).length).toBeLessThanOrEqual(60);
	});

	it("shows empty bars and every row its reason when no check could run", async () => {
		const dialog = await theDialogFor(
			aRealityCheckAnswer({
				determination: "NotEnoughEvidence",
				standing: "NotDetermined",
				readings: {
					50: "NotEvaluated",
					70: "NotEvaluated",
					85: "NotEvaluated",
					95: "NotEvaluated",
				},
				unevaluable: STANDARD_WINDOW_DAYS.flatMap((window) =>
					fourChecksOfTheWindow(window, 1),
				),
				periodActuals: { 7: 1 },
			}),
		);

		expect(theBars(dialog).map(barValue)).toEqual(["0", "0", "0", "0"]);
		expect(
			linesReading(dialog, "Not tested — no check could run"),
		).toHaveLength(4);
		expect(periodHeaderText(periodGroup(theTableIn(dialog), 7))).toMatch(
			/1 Work Item completed$/,
		);
		expect(
			linesReading(
				theTableIn(dialog),
				"Not enough history in this window to check: 1 day with completed Work Items, 5 needed.",
			),
		).toHaveLength(16);
	});

	it.each([
		{ tone: "success", answer: () => aRealityCheckAnswer() },
		{
			tone: "warning",
			answer: () =>
				aRealityCheckAnswer({
					determination: "SomeWindowsSound",
					standing: "Outside",
				}),
		},
	])(
		"colours the badge $tone as its window stood",
		async ({ tone, answer }) => {
			const dialog = await theDialogFor(answer());

			expect(
				within(dialog)
					.getByText(/^Your 30-day sampling window: /)
					.closest(".MuiChip-root"),
			).toHaveClass(`MuiChip-color${tone[0].toUpperCase()}${tone.slice(1)}`);
		},
	);

	it("says on the badge's focus what held up means and which windows could not be checked", async () => {
		const dialog = await theDialogFor(coastalSurvey());
		const badge = within(dialog)
			.getByText("Your 30-day sampling window: fine")
			.closest<HTMLElement>(".MuiChip-root") as HTMLElement;
		vi.useFakeTimers({ shouldAdvanceTime: true });

		await tabUntilFocused(badge);
		const tooltip = await screen.findByRole("tooltip");
		expect(badge).not.toHaveAttribute("aria-label");
		expect(tooltip).toHaveTextContent(heldUpMeans);
		expect(tooltip).toHaveTextContent(
			"The 14-day sampling window could not be checked, so it is not counted either way.",
		);
		await userEvent.keyboard("{ArrowDown}");
		expect(badge).toHaveAccessibleDescription(
			expect.stringContaining(heldUpMeans),
		);
		await theDelayedOpeningIsOver();
		await userEvent.keyboard("{Escape}");
		await theTooltipGone();
		expect(screen.getByRole("dialog")).toBeInTheDocument();
	});

	it("names, orders and scores no sampling window, and says none of the sentences it replaced", async () => {
		const dialog = await theDialogFor(
			aRealityCheckAnswer({
				currentSettingDays: 14,
				soundWindowDays: [30, 60, 90],
				determination: "SomeWindowsSound",
				standing: "Outside",
				heldCounts: { 50: 6, 70: 9, 85: 11, 95: 12 },
			}),
		);
		// Above the table only the unit's own window is named.
		const above = (dialog.textContent ?? "").split("Sampling window")[0];
		expect(above.match(/\d+-day/g)).toEqual(["14-day"]);

		await userEvent.hover(
			within(dialog).getByText("Your 14-day sampling window: did not hold up"),
		);
		const badgeWords = readingOf(await screen.findByRole("tooltip"));
		await userEvent.click(
			within(dialog).getByRole("button", { name: EXPLANATION_NAME }),
		);
		const explanation = readingOf(
			await screen.findByRole("dialog", { name: EXPLANATION_NAME }),
		);

		expect(badgeWords).not.toMatch(/\d+-day/);
		expect(explanation).not.toMatch(/\d+-day/);
		for (const words of [dialog.textContent ?? "", badgeWords, explanation]) {
			expect(words).not.toMatch(RANKING);
			for (const retired of RETIRED_SENTENCES) {
				expect(words).not.toMatch(retired);
			}
		}
	});

	it("adds no control but the explanation, and leaves only its own two buttons behind once closed", async () => {
		const dialog = await theDialogFor(aRealityCheckAnswer());
		for (const role of [
			"textbox",
			"spinbutton",
			"combobox",
			"checkbox",
			"switch",
			"radio",
			"slider",
		]) {
			expect(within(dialog).queryAllByRole(role), role).toHaveLength(0);
		}
		const nameOf = (button: HTMLElement) =>
			button.getAttribute("aria-label") ?? readingOf(button);
		expect(within(dialog).getAllByRole("button").map(nameOf).sort()).toEqual([
			EXPLANATION_NAME,
			"Close",
			"Close",
			"Run again",
		]);

		await userEvent.keyboard("{Escape}");
		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());

		expect(screen.queryAllByRole("table")).toHaveLength(0);
		expect(screen.getAllByRole("button").map(nameOf)).toEqual([
			"What does the reality check do?",
			"Run reality check",
		]);
	});

	it("keeps the explanation and the credit one press away, and Escape closes them before the dialog", async () => {
		const dialog = await theDialogFor(coastalSurvey());
		const icon = within(dialog).getByRole("button", { name: EXPLANATION_NAME });
		const explanation = () =>
			screen.queryByRole("dialog", { name: EXPLANATION_NAME });

		expect(linesReading(dialog, CREDIT_LEAD)).toHaveLength(0);
		await userEvent.hover(icon);
		expect(await screen.findByRole("tooltip")).toHaveTextContent(
			EXPLANATION_NAME,
		);
		expect(explanation()).toBeNull();

		await userEvent.click(icon);
		const opened = await screen.findByRole("dialog", {
			name: EXPLANATION_NAME,
		});
		expect(opened).toHaveTextContent(
			"4 of the 16 scenarios could not run and are left out of every count.",
		);
		const article = within(opened).getByRole("link", {
			name: FULL_MONTE.title,
		});
		expect(article).toHaveAttribute("href", FULL_MONTE.url);
		expect(article).toHaveAttribute("target", "_blank");
		expect(article).toHaveAttribute("rel", "noopener noreferrer");
		await userEvent.tab();
		expect(article).toHaveFocus();

		await userEvent.keyboard("{Escape}");
		await waitFor(() => expect(explanation()).toBeNull());
		expect(icon).toHaveFocus();
		await userEvent.keyboard("{Escape}");
		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
	});
});
