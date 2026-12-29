import { act, fireEvent, render, screen } from "@testing-library/react";
import dayjs from "dayjs";
import { parse, valueFromASTUntyped, visit } from "graphql";
import { type ComponentType, createElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ErrorSnackbarContext } from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";

/**
 * The backtest as a page composes it: the form is handed what the hook returns, a reader picks and types, and the server
 * is stood in for. The calendar controls are replaced by ones that hand over a day at once, and the throughput charts of
 * the other tabs ask nothing.
 */
type Choices = Readonly<Record<string, unknown>>;
type Question = {
	readonly choices: Choices;
	readonly answer: (value: unknown) => void;
	readonly fail: (reason: unknown) => void;
};
type PickDay = (day: dayjs.Dayjs | null) => void;

const page = vi.hoisted(() => ({
	ask: vi.fn<(document: unknown, variables: object) => Promise<unknown>>(),
	showError: vi.fn(),
	calendars: new Map<string, unknown>(),
}));

vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl: page.ask }));
vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => (key === "workItems" ? "Work Items" : key),
	}),
}));
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));
vi.mock("../../flow-metrics", async (importOriginal) => ({
	...(await importOriginal<object>()),
	useThroughputOfBacktest: () => ({
		historical: null,
		actual: null,
		isLoading: false,
		errorMessage: null,
	}),
}));
vi.mock("@mui/x-date-pickers/DatePicker", () => ({
	DatePicker: ({ label, onChange }: { label: string; onChange: unknown }) => {
		page.calendars.set(label, onChange);
		return null;
	},
}));

const parts = {
	...import.meta.glob<Record<string, unknown>>("./useBacktest.ts", {
		eager: true,
	}),
	...import.meta.glob<Record<string, unknown>>("./BacktestForecaster.tsx", {
		eager: true,
	}),
};
const useBacktest = parts["./useBacktest.ts"]?.useBacktest as (
	leafUnit: object,
	hasForecastFilter: boolean,
) => object;
const Form = parts["./BacktestForecaster.tsx"]?.default as ComponentType<
	Record<string, unknown>
>;

const TYPING_STOPS = 300;
const lastChanged = new Date(2026, 8, 30);

const leafUnit = (id: number, usesFixedDates = false) => ({
	id,
	name: "Checkout",
	workItemTypes: ["Bug"],
	lastUpdated: lastChanged,
	useFixedDatesForThroughput: usesFixedDates,
	throughputStartDate: new Date(2026, 5, 1),
	throughputEndDate: new Date(2026, 7, 15),
});

const Page = ({
	unit,
	hasForecastFilter,
}: {
	readonly unit: ReturnType<typeof leafUnit>;
	readonly hasForecastFilter: boolean;
}) =>
	createElement(Form, {
		...useBacktest(unit, hasForecastFilter),
		team: unit,
		hasForecastFilter,
	});

/** What was asked, by the names the server gives the choices, whatever the web app calls its variables. */
const choicesIn = (document: unknown, variables: object): Choices => {
	const choices: Record<string, unknown> = {};
	visit(parse(String(document)), {
		Field: ({ name, arguments: given = [] }) => {
			if (!["unit", "backtest"].includes(name.value)) return;
			for (const { name: choice, value } of given) {
				const asked = valueFromASTUntyped(value, { ...variables });
				if (choice.value === "input") {
					Object.assign(choices, { filter: "AS_CONFIGURED" }, asked);
				} else {
					choices[choice.value] = asked;
				}
			}
		},
	});
	return choices;
};

let asked: Question[] = [];

const [units, fixedUnit] = [leafUnit(7), leafUnit(7, true)];
const pageOf = (
	unit: ReturnType<typeof leafUnit>,
	hasForecastFilter: boolean,
) =>
	createElement(
		ErrorSnackbarContext.Provider,
		{ value: { showError: page.showError } },
		createElement(Page, { unit, hasForecastFilter }),
	);

const open = ({ unit = units, hasForecastFilter = false } = {}) => {
	expect(
		useBacktest,
		"WHAT: the forecasting module has no useBacktest. WHY: the rules of waiting, late answers and kept results need one place. HOW: export the hook from backtest/useBacktest.ts.",
	).toBeDefined();
	expect(
		Form,
		"WHAT: the forecasting module has no form for the backtest. WHY: a reader picks and reads there. HOW: move BacktestForecaster to backtest/BacktestForecaster.tsx.",
	).toBeDefined();
	const { rerender } = render(pageOf(unit, hasForecastFilter));
	const other = leafUnit(8);
	return { goToAnotherUnit: () => rerender(pageOf(other, false)) };
};

const pass = (milliseconds: number) =>
	act(async () => {
		await vi.advanceTimersByTimeAsync(milliseconds);
	});
const settle = (step: () => void) =>
	act(async () => {
		step();
		await vi.advanceTimersByTimeAsync(0);
	});

const lookBack = (days: string) =>
	fireEvent.change(screen.getByRole("spinbutton"), {
		target: { value: days },
	});
const lookBackAndWait = async (days: string) => {
	lookBack(days);
	await pass(TYPING_STOPS);
};
const pick = (calendar: string, day: dayjs.Dayjs | null) =>
	act(() => (page.calendars.get(calendar) as PickDay)(day));
const chooseDateRange = () =>
	fireEvent.click(screen.getByRole("button", { name: "Date Range" }));
const justAfterMidnight = (month: number, day: number) =>
	dayjs(new Date(2026, month - 1, day, 0, 30));

/** The backtest the server would give for the question, with a number of finished items to tell answers apart. */
const backtest = (question: number, finished: number) => {
	const { startDate, endDate, historicalStartDate, historicalEndDate } =
		asked[question].choices;
	return {
		unit: {
			backtest: {
				backtest: {
					startDate,
					endDate,
					historicalStartDate,
					historicalEndDate,
					percentiles: [
						{ percentile: 95, count: 20 },
						{ percentile: 50, count: 29 },
						{ percentile: 85, count: 24 },
						{ percentile: 70, count: 26 },
					],
					actualThroughput: finished,
					filterApplied: false,
					excludedSummary: null,
				},
				refusal: null,
			},
		},
	};
};
const refused = (reason: string) => ({
	unit: { backtest: { backtest: null, refusal: { reason } } },
});

const answer = (question: number, finished = 21) =>
	settle(() => asked[question].answer(backtest(question, finished)));
const fail = (question: number, reason: unknown) =>
	settle(() => asked[question].fail(reason));

const periodsShown = () =>
	screen.queryAllByText(/^Period:/).map(({ textContent }) => textContent);
const finishedShown = (finished: number) =>
	screen.queryByText(`${finished} Work Items`);

beforeEach(() => {
	vi.useFakeTimers({ now: new Date(2026, 9, 2, 0, 30) });
	asked = [];
	page.calendars.clear();
	page.showError.mockReset();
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

describe("The backtest asks", () => {
	it.each([
		["a unit with a rolling window", units],
		["a unit that forecasts from fixed dates", fixedUnit],
	])(
		"nothing before the reader has changed something, for %s",
		async (_, unit) => {
			open({ unit });
			await pass(10 * TYPING_STOPS);

			expect(asked).toHaveLength(0);
		},
	);

	it("once the typing has stopped, for the days of the calendar before the start", async () => {
		open();
		lookBack("1");
		await pass(TYPING_STOPS - 1);
		lookBack("12");
		await pass(TYPING_STOPS - 1);
		expect(asked).toHaveLength(0);

		await pass(1);
		expect(asked.map(({ choices }) => choices)).toEqual([
			{
				level: 1,
				number: 7,
				startDate: "2026-09-01",
				endDate: "2026-10-01",
				historicalStartDate: "2026-08-20",
				historicalEndDate: "2026-08-31",
				filter: "AS_CONFIGURED",
			},
		]);
	});

	it("for the fixed dates of a unit that forecasts from them", async () => {
		open({ unit: fixedUnit });
		pick("Backtest Start Date", justAfterMidnight(9, 10));
		await pass(TYPING_STOPS);

		expect(asked.map(({ choices }) => choices)).toEqual([
			expect.objectContaining({
				startDate: "2026-09-10",
				historicalStartDate: "2026-06-01",
				historicalEndDate: "2026-08-15",
			}),
		]);
	});

	it("for the date range the reader chooses", async () => {
		open();
		chooseDateRange();
		pick("Historical Start Date", justAfterMidnight(5, 4));
		pick("Historical End Date", justAfterMidnight(7, 20));
		await pass(TYPING_STOPS);

		expect(asked.map(({ choices }) => choices)).toEqual([
			expect.objectContaining({
				historicalStartDate: "2026-05-04",
				historicalEndDate: "2026-07-20",
			}),
		]);
	});

	it("with the unit's filter until the reader switches it off, and again without it", async () => {
		open({ hasForecastFilter: true });
		await lookBackAndWait("20");
		fireEvent.click(screen.getByLabelText(/^Use filtered/));
		await pass(TYPING_STOPS);

		expect(asked.map(({ choices }) => choices.filter)).toEqual(["ON", "OFF"]);
	});
});

describe("The backtest shows", () => {
	it("the answer under the periods it was asked for", async () => {
		open();
		await lookBackAndWait("12");
		await answer(0);

		expect(periodsShown()).toEqual([
			"Period: 9/1/2026 to 10/1/2026 (historical data: 8/20/2026 to 8/31/2026)",
		]);
		expect(
			screen.getAllByText(/^\d+%: /).map(({ textContent }) => textContent),
		).toEqual([
			"50%: 29 Work Items",
			"70%: 26 Work Items",
			"85%: 24 Work Items",
			"95%: 20 Work Items",
		]);
		expect(finishedShown(21)).toBeInTheDocument();
	});

	it("only the answer to the newest question when an older one comes last", async () => {
		open();
		await lookBackAndWait("12");
		await lookBackAndWait("20");
		await answer(1, 8);
		await answer(0, 3);

		expect(finishedShown(8)).toBeInTheDocument();
		expect(finishedShown(3)).not.toBeInTheDocument();
	});

	it("nothing of the unit the reader has left", async () => {
		const { goToAnotherUnit } = open();
		await lookBackAndWait("12");
		goToAnotherUnit();
		await answer(0);

		expect(periodsShown()).toHaveLength(0);
	});
});

describe("A backtest that fails", () => {
	it.each([
		[
			"the reason",
			new Error("The server cannot be reached."),
			"The server cannot be reached.",
		],
		[
			"to try again when there is no reason",
			"gone",
			"Failed to run backtest. Please try again.",
		],
	])(
		"says %s and leaves the last result under its own periods",
		async (_said, reason, message) => {
			open();
			await lookBackAndWait("12");
			await answer(0);
			await lookBackAndWait("20");
			await fail(1, reason);

			expect(page.showError.mock.calls.map(([text]) => text)).toEqual([
				message,
			]);
			expect(periodsShown()).toEqual([
				"Period: 9/1/2026 to 10/1/2026 (historical data: 8/20/2026 to 8/31/2026)",
			]);
		},
	);

	it("because its dates do not fit, says which rule and keeps the last result", async () => {
		open();
		await lookBackAndWait("12");
		await answer(0);
		await lookBackAndWait("20");
		await settle(() => asked[1].answer(refused("PERIOD_TOO_SHORT")));

		expect(page.showError.mock.calls.map(([text]) => text)).toEqual([
			"EndDate must be at least 14 days after StartDate.",
		]);
		expect(periodsShown()).toHaveLength(1);
		expect(finishedShown(21)).toBeInTheDocument();
	});

	it("says nothing when a newer question has been asked since", async () => {
		open();
		await lookBackAndWait("12");
		await lookBackAndWait("20");
		await fail(0, new Error("Too late."));

		expect(page.showError).not.toHaveBeenCalled();
	});
});

type Emptying = {
	readonly fill: () => void;
	readonly empty: () => void;
};

const typedWindow = (emptied: string): Emptying => ({
	fill: () => lookBack("12"),
	empty: () => lookBack(emptied),
});
const pickedDay = (calendar: string, day: dayjs.Dayjs): Emptying => ({
	fill: () => {
		lookBack("12");
		pick(calendar, day);
	},
	empty: () => pick(calendar, null),
});

describe.each([
	["the window is cleared", typedWindow("")],
	["the window becomes zero", typedWindow("0")],
	[
		"the start day is removed",
		pickedDay("Backtest Start Date", justAfterMidnight(9, 1)),
	],
	[
		"the end day is removed",
		pickedDay("Backtest End Date", justAfterMidnight(10, 1)),
	],
	[
		"a day of the date range is removed",
		{
			fill: () => {
				chooseDateRange();
				pick("Historical Start Date", justAfterMidnight(5, 4));
			},
			empty: () => pick("Historical Start Date", null),
		},
	],
])("A backtest whose input is empty once %s", (_emptied, { fill, empty }) => {
	it("does not show the answer that comes before the typing pause is over", async () => {
		open();
		fill();
		await pass(TYPING_STOPS);
		empty();
		await answer(0);

		expect(periodsShown()).toHaveLength(0);
	});

	it("drops the result on screen at once and asks nothing more", async () => {
		open();
		fill();
		await pass(TYPING_STOPS);
		await answer(0);
		expect(periodsShown()).toHaveLength(1);

		empty();
		expect(periodsShown()).toHaveLength(0);
		await pass(10 * TYPING_STOPS);
		expect(asked).toHaveLength(1);
		expect(page.showError).not.toHaveBeenCalled();
	});
});
