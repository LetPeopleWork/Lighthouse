import { act, fireEvent, render, screen } from "@testing-library/react";
import dayjs from "dayjs";
import { type ComponentType, createElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ErrorSnackbarContext } from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";

/**
 * In New York it is already tomorrow in UTC late in the evening, and midnight in UTC is still yesterday. A day that travels
 * as a point in time therefore changes here, in one direction when it is sent and in the other when it is shown.
 */
type PickDay = (day: dayjs.Dayjs) => void;

const page = vi.hoisted(() => ({
	ask: vi.fn<(document: unknown, variables: object) => Promise<unknown>>(),
	calendars: new Map<string, unknown>(),
}));

vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl: page.ask }));
vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => (key === "workItems" ? "Work Items" : key),
	}),
}));
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({ licenseStatus: null }),
}));
vi.mock("../../flow-metrics", async (importOriginal) => ({
	...(await importOriginal<object>()),
	useThroughputOfBacktest: () => ({
		historical: { history: 12, total: 12 },
		actual: { history: 27, total: 21 },
		isLoading: false,
		errorMessage: null,
	}),
}));
vi.mock("../../../components/Common/Charts/BarRunChart", () => ({
	default: ({ title, startDate }: { title: string; startDate: Date }) =>
		createElement("p", null, `${title} from ${startDate.toLocaleDateString()}`),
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

const leafUnit = {
	id: 7,
	name: "Checkout",
	workItemTypes: ["Bug"],
	lastUpdated: new Date(2026, 8, 30),
	useFixedDatesForThroughput: false,
	throughputStartDate: new Date(2026, 5, 1),
	throughputEndDate: new Date(2026, 7, 15),
};

const open = () => {
	const useBacktest = parts["./useBacktest.ts"]?.useBacktest as (
		of: typeof leafUnit,
		hasForecastFilter: boolean,
	) => object;
	const Form = parts["./BacktestForecaster.tsx"]?.default as ComponentType<
		Record<string, unknown>
	>;
	expect(
		[useBacktest, Form].map((part) => typeof part),
		"WHAT: the forecasting module has no useBacktest with its form BacktestForecaster. WHY: the days a reader picks and reads pass through them. HOW: add both to modules/forecasting/backtest.",
	).toEqual(["function", "function"]);
	const Page = () =>
		createElement(Form, {
			...useBacktest(leafUnit, false),
			team: leafUnit,
			hasForecastFilter: false,
		});
	render(
		createElement(
			ErrorSnackbarContext.Provider,
			{ value: { showError: () => () => {} } },
			createElement(Page),
		),
	);
};

const lateOn = (month: number, day: number) =>
	dayjs(new Date(2026, month - 1, day, 23, 30));
const pick = (calendar: string, day: dayjs.Dayjs) =>
	act(() => (page.calendars.get(calendar) as PickDay)(day));
const press = (role: "button" | "tab", name: string) =>
	fireEvent.click(screen.getByRole(role, { name }));
const lookBack = (days: string) =>
	fireEvent.change(screen.getByRole("spinbutton"), {
		target: { value: days },
	});
const waitForTheAnswer = () =>
	act(async () => {
		await vi.advanceTimersByTimeAsync(300);
	});
/** Every day sent, however the web app nests or names its variables beside them. */
const daysAsked = () =>
	page.ask.mock.calls.map(([, variables]) =>
		Object.fromEntries(
			Object.entries(
				(variables as { input?: object }).input ?? variables,
			).filter(([, value]) => /^\d{4}-/.test(String(value))),
		),
	);

beforeEach(() => {
	vi.useFakeTimers({ now: lateOn(10, 2).toDate() });
	page.calendars.clear();
	page.ask.mockReset();
});
afterEach(() => {
	vi.useRealTimers();
});

describe("A backtest west of Greenwich, late in the evening", () => {
	it("asks for the picked start and end, and for the days before that start", async () => {
		page.ask.mockReturnValue(new Promise(() => {}));
		open();
		pick("Backtest Start Date", lateOn(8, 10));
		pick("Backtest End Date", lateOn(9, 5));
		lookBack("12");
		await waitForTheAnswer();

		expect(daysAsked()).toEqual([
			{
				startDate: "2026-08-10",
				endDate: "2026-09-05",
				historicalStartDate: "2026-07-29",
				historicalEndDate: "2026-08-09",
			},
		]);
	});

	it("asks for both picked days of a chosen history", async () => {
		page.ask.mockReturnValue(new Promise(() => {}));
		open();
		press("button", "Date Range");
		pick("Historical Start Date", lateOn(5, 4));
		pick("Historical End Date", lateOn(7, 20));
		await waitForTheAnswer();

		expect(daysAsked()).toEqual([
			expect.objectContaining({
				historicalStartDate: "2026-05-04",
				historicalEndDate: "2026-07-20",
			}),
		]);
	});

	it("shows the answered days unchanged, under its periods and over both throughput charts", async () => {
		page.ask.mockResolvedValue({
			unit: {
				backtest: {
					backtest: {
						startDate: "2026-08-10",
						endDate: "2026-09-05",
						historicalStartDate: "2026-07-29",
						historicalEndDate: "2026-08-09",
						percentiles: [{ percentile: 85, count: 24 }],
						actualThroughput: 21,
						filterApplied: false,
						excludedSummary: null,
					},
					refusal: null,
				},
			},
		});
		open();
		lookBack("12");
		await waitForTheAnswer();

		expect(screen.getByText(/^Period:/).textContent).toBe(
			"Period: 8/10/2026 to 9/5/2026 (historical data: 7/29/2026 to 8/9/2026)",
		);
		press("tab", "Historical Throughput");
		expect(
			screen.getByText("Historical Throughput from 7/29/2026"),
		).toBeInTheDocument();
		press("tab", "Actual Throughput");
		expect(
			screen.getByText("Actual Throughput from 8/10/2026"),
		).toBeInTheDocument();
	});
});
