import { act, fireEvent, render, screen } from "@testing-library/react";
import dayjs, { type Dayjs } from "dayjs";
import { type ComponentProps, useState } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { RunChartData } from "../../../models/Metrics/RunChartData";
import { Team } from "../../../models/Team/Team";
import BacktestForecaster, { type HistoricalMode } from "./BacktestForecaster";

type Calendar = {
	label: string;
	onChange: (day: Dayjs | null) => void;
	minDate?: Dayjs;
	maxDate?: Dayjs;
};

const page = vi.hoisted(() => ({
	calendars: new Map<string, unknown>(),
	licenseStatus: null as { canUsePremiumFeatures: boolean } | null,
	throughputAsked: vi.fn(),
}));

vi.mock("@mui/x-date-pickers/DatePicker", () => ({
	DatePicker: (calendar: Calendar) => {
		page.calendars.set(calendar.label, calendar);
		return null;
	},
}));
vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({ getTerm: (key: string) => key }),
}));
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({ licenseStatus: page.licenseStatus }),
}));
vi.mock("../../flow-metrics", async (importOriginal) => ({
	...(await importOriginal<object>()),
	useThroughputOfBacktest: (...asked: unknown[]) => {
		page.throughputAsked(...asked);
		return {
			historical: new RunChartData({}, 30, 15),
			actual: new RunChartData({}, 30, 15),
			isLoading: false,
			errorMessage: null,
		};
	},
}));
vi.mock("./BacktestResultDisplay", () => ({
	default: () => <div data-testid="results" />,
}));
vi.mock("../../../components/Common/Charts/BarRunChart", () => ({
	default: ({ title, startDate }: { title: string; startDate: Date }) => (
		<div data-testid="chart">{`${title} from ${startDate.getDate()}`}</div>
	),
}));

const day = (dayOfMay: number) => dayjs(new Date(2026, 4, dayOfMay, 12));
const calendar = (label: string) => page.calendars.get(label) as Calendar;
const shownDay = (value: Dayjs | undefined) => value?.format("YYYY-MM-DD");

type Props = ComponentProps<typeof BacktestForecaster>;

const Form = (given: Partial<Props>) => {
	const [mode, setMode] = useState<HistoricalMode>("rolling");
	const [windowDays, setWindowDays] = useState<number | "">(30);
	return (
		<BacktestForecaster
			team={new Team()}
			backtestResult={null}
			onClearBacktestResult={() => {}}
			hasForecastFilter={true}
			applyFilterOverride={true}
			onApplyFilterOverrideChange={() => {}}
			startDate={day(1)}
			endDate={day(30)}
			historicalFixedStartDate={day(2)}
			historicalFixedEndDate={day(20)}
			onStartDateChange={() => {}}
			onEndDateChange={() => {}}
			onHistoricalFixedStartDateChange={() => {}}
			onHistoricalFixedEndDateChange={() => {}}
			onInputChange={() => {}}
			realityCheck={null}
			{...given}
			historicalMode={mode}
			onHistoricalModeChange={(next) => {
				setMode(next);
				given.onHistoricalModeChange?.(next);
			}}
			historicalWindowDays={windowDays}
			onHistoricalWindowDaysChange={(next) => {
				setWindowDays(next);
				given.onHistoricalWindowDaysChange?.(next);
			}}
		/>
	);
};

const press = (name: string) =>
	fireEvent.click(screen.getByRole("button", { name }));

describe("The form of the backtest", () => {
	beforeEach(() => {
		page.calendars.clear();
		page.licenseStatus = { canUsePremiumFeatures: true };
		page.throughputAsked.mockClear();
	});

	it("tells the page of every picked day and keeps each calendar within the days beside it", () => {
		const onInputChange = vi.fn();
		const onHistoricalModeChange = vi.fn();
		render(
			<Form
				onInputChange={onInputChange}
				onHistoricalModeChange={onHistoricalModeChange}
			/>,
		);
		const told = (label: string, picked: Dayjs | null) => {
			onInputChange.mockClear();
			act(() => calendar(label).onChange(picked));
			return onInputChange.mock.calls;
		};

		expect(shownDay(calendar("Backtest Start Date").maxDate)).toBe(
			"2026-05-16",
		);
		expect(told("Backtest Start Date", day(3))).toEqual([[true]]);
		expect(told("Backtest Start Date", null)).toEqual([[false]]);
		expect(told("Backtest End Date", day(29))).toEqual([[true]]);
		expect(told("Backtest End Date", null)).toEqual([[false]]);

		press("Rolling Period");
		expect(onHistoricalModeChange).not.toHaveBeenCalled();

		onInputChange.mockClear();
		press("Date Range");
		expect(onInputChange.mock.calls).toEqual([[true]]);
		expect(shownDay(calendar("Historical Start Date").maxDate)).toBe(
			"2026-05-19",
		);
		expect(told("Historical Start Date", day(4))).toEqual([[true]]);
		expect(told("Historical Start Date", null)).toEqual([[false]]);
		expect(told("Historical End Date", day(19))).toEqual([[true]]);
		expect(told("Historical End Date", null)).toEqual([[false]]);
	});

	it("puts a window outside 1 to 365 days back inside on leaving the field, and leaves an empty one empty", () => {
		const onHistoricalWindowDaysChange = vi.fn();
		const onInputChange = vi.fn();
		render(
			<Form
				onHistoricalWindowDaysChange={onHistoricalWindowDaysChange}
				onInputChange={onInputChange}
			/>,
		);
		const field = screen.getByRole("spinbutton");
		expect(field).toHaveAttribute("min", "1");
		expect(field).toHaveAttribute("max", "365");

		fireEvent.change(field, { target: { value: "" } });
		expect(onInputChange.mock.calls).toEqual([[false]]);
		fireEvent.blur(field);
		expect(onHistoricalWindowDaysChange.mock.calls).toEqual([[""]]);
		expect(field).toHaveValue(null);

		onInputChange.mockClear();
		fireEvent.change(field, { target: { value: "400" } });
		expect(onInputChange.mock.calls).toEqual([[true]]);
		onInputChange.mockClear();
		fireEvent.blur(field);
		expect(onHistoricalWindowDaysChange).toHaveBeenLastCalledWith(365);
		expect(onInputChange.mock.calls).toEqual([[true]]);
		expect(field).toHaveValue(365);
	});

	it("shows one result tab at a time and asks for filtered Throughput while the switch is on", () => {
		render(
			<Form
				backtestResult={{
					startDate: new Date(2026, 4, 3),
					endDate: new Date(2026, 4, 30),
					historicalStartDate: new Date(2026, 3, 7),
					historicalEndDate: new Date(2026, 4, 2),
					percentiles: [],
					actualThroughput: 12,
				}}
			/>,
		);
		const shown = () => ({
			panel: screen.getByRole("tabpanel").id,
			results: screen.queryAllByTestId("results").length,
			charts: screen
				.queryAllByTestId("chart")
				.map(({ textContent }) => textContent),
		});
		const open = (name: string) =>
			fireEvent.click(screen.getByRole("tab", { name }));

		expect(page.throughputAsked.mock.lastCall?.[2]).toBe(true);
		expect(shown()).toEqual({
			panel: "backtest-tabpanel-0",
			results: 1,
			charts: [],
		});
		open("Historical Throughput");
		expect(shown()).toEqual({
			panel: "backtest-tabpanel-1",
			results: 0,
			charts: ["Historical Throughput from 7"],
		});
		open("Actual Throughput");
		expect(shown()).toEqual({
			panel: "backtest-tabpanel-2",
			results: 0,
			charts: ["Actual Throughput from 3"],
		});
	});

	it("offers no filter switch while the licence is not known", () => {
		page.licenseStatus = null;
		render(<Form />);

		expect(screen.queryByRole("switch")).not.toBeInTheDocument();
	});
});
