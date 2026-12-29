import { act, render, screen } from "@testing-library/react";
import dayjs from "dayjs";
import { type ComponentType, createElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ErrorSnackbarContext } from "../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";

/**
 * In New York it is already tomorrow in UTC late in the evening, and midnight in UTC is still yesterday. A day that travels
 * as a point in time therefore changes here, in one direction when it is sent and in the other when it is shown.
 */
type PickDay = (day: dayjs.Dayjs) => void;

const page = vi.hoisted(() => ({
	ask: vi.fn<(document: unknown, variables: object) => Promise<unknown>>(),
	calendars: new Map<string, unknown>(),
	types: { add: undefined as unknown },
}));

vi.mock("../../services/Api/askGraphQl", () => ({ askGraphQl: page.ask }));
vi.mock("../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => (key === "workItems" ? "Work Items" : key),
	}),
}));
vi.mock("../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({ licenseStatus: null }),
}));
vi.mock("@mui/x-date-pickers/DatePicker", () => ({
	DatePicker: ({ label, onChange }: { label: string; onChange: unknown }) => {
		page.calendars.set(label, onChange);
		return null;
	},
}));
vi.mock("../../components/Common/ItemListManager/ItemListManager", () => ({
	default: ({ onAddItem }: { onAddItem: unknown }) => {
		page.types.add = onAddItem;
		return null;
	},
}));

const parts = {
	...import.meta.glob<Record<string, unknown>>("./*/use*Forecast.ts", {
		eager: true,
	}),
	...import.meta.glob<Record<string, unknown>>("./*/*Forecaster.tsx", {
		eager: true,
	}),
};

const unit = { level: 1, number: 7, updatedAt: 1 };

const open = (folder: string, hook: string, form: string) => {
	const useForecast = parts[`./${folder}/${hook}.ts`]?.[hook] as (
		of: typeof unit,
		hasForecastFilter: boolean,
	) => object;
	const Form = parts[`./${folder}/${form}.tsx`]?.default as ComponentType<
		Record<string, unknown>
	>;
	expect(
		[useForecast, Form].map((part) => typeof part),
		`WHAT: the forecasting module has no ${hook} with its form ${form}. WHY: the days a reader picks and reads pass through them. HOW: add both to modules/forecasting/${folder}.`,
	).toEqual(["function", "function"]);
	const Page = () =>
		createElement(Form, {
			...useForecast(unit, false),
			forecastInputCandidates: null,
			workItemTypes: [],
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
const waitForTheAnswer = () =>
	act(async () => {
		await vi.advanceTimersByTimeAsync(300);
	});
const daysAsked = () =>
	page.ask.mock.calls.flatMap(([, variables]) =>
		Object.values(variables).filter((value) => /^\d{4}-/.test(String(value))),
	);

beforeEach(() => {
	vi.useFakeTimers({ now: lateOn(10, 2).toDate() });
	page.calendars.clear();
	page.ask.mockReset();
});
afterEach(() => {
	vi.useRealTimers();
});

describe("West of Greenwich, late in the evening", () => {
	it("a manual forecast asks for the picked day and shows the answered one unchanged", async () => {
		const itemCounts = [{ percentile: 85, count: 4 }];
		const day = { percentile: 85, expectedDate: "2026-10-24" };
		page.ask.mockResolvedValue({
			unit: {
				manualForecast: {
					dates: [{ ...day, beyondHorizon: false, filterApplied: false }],
					itemCounts,
					likelihood: 18.1,
					filterApplied: false,
					hasSufficientData: true,
				},
			},
		});
		open("manual", "useManualForecast", "ManualForecaster");
		pick("Target Date", lateOn(10, 16));
		await waitForTheAnswer();

		expect(daysAsked()).toEqual(["2026-10-16"]);
		expect(screen.getByText("10/24/2026")).toBeInTheDocument();
		expect(
			screen.getByText(
				"How Many Work Items will you get done till 10/16/2026?",
			),
		).toBeInTheDocument();
	});

	it("a forecast of new items asks for the three picked days and names the target unchanged", async () => {
		page.ask.mockResolvedValue({
			unit: {
				newItemForecast: { itemCounts: [{ percentile: 85, count: 21 }] },
			},
		});
		open("new-items", "useNewItemForecast", "NewItemForecaster");
		act(() => (page.types.add as (type: string) => void)("Bug"));
		pick("From", lateOn(9, 10));
		pick("To", lateOn(9, 30));
		pick("Target Date", lateOn(10, 23));
		await waitForTheAnswer();

		expect(daysAsked().toSorted()).toEqual([
			"2026-09-10",
			"2026-09-30",
			"2026-10-23",
		]);
		expect(
			screen.getByText(
				"How many Bug Work Items will you add until 2026-10-23?",
			),
		).toBeInTheDocument();
	});
});
