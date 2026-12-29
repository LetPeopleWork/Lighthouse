import { act, fireEvent, render, screen } from "@testing-library/react";
import { parse, valueFromASTUntyped, visit } from "graphql";
import { type ComponentType, createElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";

/**
 * The reality check of a leaf unit as the Forecast tab places it: a reader presses, the server is stood in for, and the
 * dialog is read. The answer is one check of one sampling window, which is all the words need.
 */
type Question = {
	readonly choices: Readonly<Record<string, unknown>>;
	readonly answer: (value: unknown) => void;
	readonly fail: (reason: unknown) => void;
};

const page = vi.hoisted(() => ({
	ask: vi.fn<(document: unknown, variables: object) => Promise<unknown>>(),
	report: vi.fn(),
}));

vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl: page.ask }));
vi.mock("../../../services/UsageData/usageDataReporter", () => ({
	useUsageDataReporter: () => page.report,
}));
vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => (key === "workItems" ? "Work Items" : key),
	}),
}));

const Check = import.meta.glob<Record<string, unknown>>(
	"./ForecastRealityCheck.tsx",
	{ eager: true },
)["./ForecastRealityCheck.tsx"]?.default as ComponentType<
	Record<string, unknown>
>;

const choicesIn = (document: unknown, variables: object) => {
	const choices: Record<string, unknown> = {};
	visit(parse(String(document)), {
		Field: ({ name, arguments: given = [] }) => {
			if (!["unit", "realityCheck"].includes(name.value)) return;
			if (name.value === "realityCheck") choices.filter = "AS_CONFIGURED";
			for (const { name: choice, value } of given) {
				choices[choice.value] = valueFromASTUntyped(value, { ...variables });
			}
		},
	});
	return choices;
};

let asked: Question[] = [];

const open = (applyFilterOverride?: boolean) => {
	expect(
		Check,
		"WHAT: the forecasting module has no reality check. WHY: the Forecast tab takes it from there. HOW: move ForecastRealityCheck to reality-check/ForecastRealityCheck.tsx.",
	).toBeDefined();
	return render(
		createElement(Check, {
			teamId: 42,
			unitName: "Ocean Explorer",
			applyFilterOverride,
		}),
	);
};

const settle = (step: () => void) =>
	act(async () => {
		step();
		await vi.advanceTimersByTimeAsync(0);
	});
const press = (name: string) =>
	settle(() => fireEvent.click(screen.getByRole("button", { name })));
const closeTheDialog = async () => {
	await settle(() =>
		fireEvent.click(screen.getAllByRole("button", { name: "Close" })[0]),
	);
	await act(async () => {
		await vi.advanceTimersByTimeAsync(1000);
	});
};

type Verdict = {
	readonly determination?: string;
	readonly standing?: string;
	readonly notTested?: string | null;
	readonly couldNotRun?: "TOO_FEW_ACTIVE_DAYS" | "DEGENERATE_FORECAST";
};

const check = ({
	determination = "ALL_WINDOWS_ALIKE",
	standing = "INSIDE",
	notTested = null,
	couldNotRun,
}: Verdict = {}) => {
	const days = {
		horizonDays: 7,
		scoredPeriodStart: "2026-09-26",
		scoredPeriodEnd: "2026-10-02",
	};
	const ran = couldNotRun === undefined;
	return {
		unit: {
			realityCheck: {
				anchorDate: "2026-10-02",
				standardWindowDays: [30],
				sampledWindowDays: [30],
				sampledHorizonDays: [7],
				confidenceLevels: [85],
				filterApplied: false,
				excludedSummary: null,
				minimumActiveDays: 5,
				denominator: {
					runsAttempted: 1,
					runsEvaluated: ran ? 1 : 0,
					levelsPerRun: 1,
					scoresEvaluated: ran ? 1 : 0,
				},
				soundWindow: {
					soundWindowDays: standing === "INSIDE" ? [30] : [],
					unevaluatedWindowDays: ran ? [] : [30],
					determination,
					currentSettingDays: 30,
					currentSettingWasTested: notTested === null,
					currentSettingStanding: standing,
					currentSettingNotTestedReason: notTested,
				},
				levelCoverage: [
					{
						confidenceLevel: 85,
						heldCount: ran ? 1 : 0,
						expectedHeldCount: ran ? 0.85 : 0,
						reading: ran ? "SOMETIMES_HELD" : "NOT_EVALUATED",
					},
				],
				scoredPeriods: [{ ...days, actualCompleted: 6 }],
				cells: [
					{
						...days,
						samplingWindowDays: 30,
						historyWindowStart: "2026-08-27",
						historyWindowEnd: "2026-09-25",
						sufficiency: {
							isSufficient: ran,
							reason: couldNotRun ?? "SUFFICIENT",
							daysWithCompletedWork: ran ? 20 : 1,
						},
						forecast: ran ? [{ probability: 85, value: 5 }] : null,
						actualCompleted: ran ? 6 : null,
						outcome: ran ? "WITHIN_BAND" : null,
						levelOutcomes: ran
							? [{ confidenceLevel: 85, forecastValue: 5, held: true }]
							: null,
					},
				],
			},
		},
	};
};
const answer = (question: number, verdict?: Verdict) =>
	settle(() => asked[question].answer(check(verdict)));
const aCheckWasRun = [{ name: UsageDataEventName.TeamForecastRealityCheckRun }];

beforeEach(() => {
	vi.useFakeTimers({ now: new Date(2026, 9, 2, 0, 30) });
	asked = [];
	page.report.mockReset();
	page.ask.mockReset();
	page.ask.mockImplementation(
		(document, variables) =>
			new Promise((resolve, reject) => {
				asked.push({
					choices: choicesIn(document, variables),
					answer: resolve,
					fail: reject,
				});
			}),
	);
});
afterEach(() => {
	vi.useRealTimers();
});

describe("The reality check asks", () => {
	it.each([
		["what the unit's settings say", undefined, "AS_CONFIGURED"],
		["with the filter", true, "ON"],
		["without the filter", false, "OFF"],
	])("at once when pressed, %s", async (_how, applied, filter) => {
		open(applied);
		expect(asked).toHaveLength(0);

		await press("Run reality check");

		expect(asked.map(({ choices }) => choices)).toEqual([
			{ level: 1, number: 42, filter },
		]);
	});

	it("once while it runs, however the reader tries again, and afresh once it answered", async () => {
		open();
		await press("Run reality check");
		expect(screen.getByText("Crunching the numbers…")).toBeInTheDocument();
		expect(screen.getByRole("button", { name: "Run again" })).toBeDisabled();
		await closeTheDialog();
		await press("Run reality check");
		expect(asked).toHaveLength(1);

		await answer(0);
		await press("Run again");

		expect(asked).toHaveLength(2);
	});
});

describe("The reality check shows", () => {
	it.each([
		["Your 30-day sampling window: fine", {}],
		[
			"Your 30-day sampling window: did not hold up",
			{ determination: "SOME_WINDOWS_SOUND", standing: "OUTSIDE" },
		],
		[
			"Your 30-day sampling window: did not hold up (no window did)",
			{ determination: "NO_WINDOW_SOUND", standing: "OUTSIDE" },
		],
		[
			"Your 30-day sampling window: could not be checked",
			{ determination: "NOT_ENOUGH_EVIDENCE", standing: "NOT_DETERMINED" },
		],
		[
			"Your team forecasts from fixed dates: sampling window not tested",
			{ standing: "NOT_TESTED", notTested: "USES_FIXED_DATES" },
		],
		[
			"Your sampling window: not tested (not a positive number of days)",
			{ standing: "NOT_TESTED", notTested: "NOT_A_POSITIVE_LENGTH" },
		],
	])("%s", async (words, verdict) => {
		open();
		await press("Run reality check");
		await answer(0, verdict);

		expect(screen.getByText(words)).toBeInTheDocument();
	});

	it("whose forecasts were checked, by the unit's name", async () => {
		open();
		await press("Run reality check");
		await answer(0);

		expect(
			screen.getByRole("region", {
				name: "Forecasts checked for Ocean Explorer, by forecast horizon and sampling window",
			}),
		).toBeInTheDocument();
	});

	it.each([
		[
			"TOO_FEW_ACTIVE_DAYS" as const,
			"Not enough history in this window to check: 1 day with completed Work Items, 5 needed.",
		],
		[
			"DEGENERATE_FORECAST" as const,
			"No forecast could be worked out from the history in this window.",
		],
	])("why a check could not run: %s", async (couldNotRun, words) => {
		open();
		await press("Run reality check");
		await answer(0, {
			couldNotRun,
			determination: "NOT_ENOUGH_EVIDENCE",
			standing: "NOT_DETERMINED",
		});

		expect(screen.getByText(words)).toBeInTheDocument();
		expect(
			screen.getByText("Not tested — no check could run"),
		).toBeInTheDocument();
	});

	it.each([
		[
			"the reason",
			new Error("The server cannot be reached."),
			"The server cannot be reached.",
		],
		[
			"to try again when there is no reason",
			"gone",
			"The reality check could not be run. Please try again.",
		],
	])("%s when it fails", async (_said, reason, message) => {
		open();
		await press("Run reality check");
		await settle(() => asked[0].fail(reason));

		expect(screen.getByRole("alert")).toHaveTextContent(message);
		expect(page.report).not.toHaveBeenCalled();
	});
});

describe("The use of the reality check", () => {
	it("is noted once for each answer the reader is shown", async () => {
		open();
		await press("Run reality check");
		expect(page.report).not.toHaveBeenCalled();

		await answer(0);
		expect(page.report.mock.calls).toEqual([aCheckWasRun]);
	});

	it("is not noted for an answer that comes after the dialog was closed, and the next press asks afresh", async () => {
		open();
		await press("Run reality check");
		await closeTheDialog();
		await answer(0);
		expect(page.report).not.toHaveBeenCalled();

		await press("Run reality check");

		expect(asked).toHaveLength(2);
	});

	it("is not noted for an answer that comes after the reader left the tab", async () => {
		const { unmount } = open();
		await press("Run reality check");
		unmount();
		await answer(0);

		expect(page.report).not.toHaveBeenCalled();
	});
});
