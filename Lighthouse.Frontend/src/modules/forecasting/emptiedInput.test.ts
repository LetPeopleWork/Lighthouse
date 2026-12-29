import { act, renderHook } from "@testing-library/react";
import dayjs from "dayjs";
import { createElement, type ReactNode } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ErrorSnackbarContext } from "../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { useManualForecast } from "./manual/useManualForecast";
import { useNewItemForecast } from "./new-items/useNewItemForecast";

const server = vi.hoisted(() => ({
	ask: vi.fn<() => Promise<unknown>>(),
	showError: vi.fn(),
	report: vi.fn(),
}));

vi.mock("../../services/Api/askGraphQl", () => ({ askGraphQl: server.ask }));
vi.mock("../../services/UsageData/usageDataReporter", () => ({
	useUsageDataReporter: () => server.report,
}));

type Manual = ReturnType<typeof useManualForecast>;
type NewItems = ReturnType<typeof useNewItemForecast>;
type Change<T> = (form: T) => void;

const TYPING_STOPS = 300;
const unit = { level: 1, number: 7 };
const someDay = dayjs(new Date(2026, 9, 16));
const firstDay = dayjs(new Date(2026, 8, 1));

let settle: {
	answer: (value: unknown) => void;
	fail: (reason: unknown) => void;
}[] = [];

const inTheApp = ({ children }: { children: ReactNode }) =>
	createElement(
		ErrorSnackbarContext.Provider,
		{ value: { showError: server.showError } },
		children,
	);

const pass = (milliseconds: number) =>
	act(async () => {
		await vi.advanceTimersByTimeAsync(milliseconds);
	});

const soon = (step: () => void) =>
	act(async () => {
		step();
		await vi.advanceTimersByTimeAsync(0);
	});

const manualAnswer = {
	unit: {
		manualForecast: {
			dates: [],
			itemCounts: [],
			likelihood: null,
			filterApplied: false,
			excludedSummary: null,
			hasSufficientData: true,
		},
	},
};
const newItemAnswer = { unit: { newItemForecast: { itemCounts: [] } } };

const openManual = () => {
	const { result } = renderHook(() => useManualForecast(unit, false), {
		wrapper: inTheApp,
	});
	return {
		change: (change: Change<Manual>) => act(() => change(result.current)),
		answer: manualAnswer,
		shown: () => result.current.manualForecastResult,
	};
};
const openNewItems = () => {
	const { result } = renderHook(() => useNewItemForecast(unit), {
		wrapper: inTheApp,
	});
	return {
		change: (change: Change<NewItems>) => act(() => change(result.current)),
		answer: newItemAnswer,
		shown: () => result.current.newItemForecastResult,
	};
};

const typed = (items: number | null) => (form: Manual) =>
	form.onRemainingItemsChange(items);
const picked = (day: dayjs.Dayjs | null) => (form: Manual) =>
	form.onTargetDateChange(day);
const chosen = (types: string[]) => (form: NewItems) =>
	form.onWorkItemTypesChange(types);

const manual = (fill: Change<Manual>, empty: Change<Manual>) => () => {
	const { change, ...form } = openManual();
	return { ...form, fill: () => change(fill), empty: () => change(empty) };
};
const newItems = (empty: Change<NewItems>) => () => {
	const { change, ...form } = openNewItems();
	return {
		...form,
		fill: () =>
			change((form) => {
				form.onStartDateChange(firstDay);
				form.onWorkItemTypesChange(["Bug"]);
			}),
		empty: () => change(empty),
	};
};

beforeEach(() => {
	vi.useFakeTimers({ now: new Date(2026, 9, 2, 9) });
	settle = [];
	server.showError.mockReset();
	server.ask.mockReset();
	server.ask.mockImplementation(
		() =>
			new Promise((answer, fail) => {
				settle.push({ answer, fail });
			}),
	);
});
afterEach(() => {
	vi.useRealTimers();
});

describe.each([
	["the number is cleared", manual(typed(12), typed(null))],
	["the number becomes zero", manual(typed(12), typed(0))],
	["the only target day is removed", manual(picked(someDay), picked(null))],
	["the last type is removed", newItems(chosen([]))],
	["a day is cleared", newItems((form) => form.onStartDateChange(null))],
])("A forecast whose input is empty once %s", (_emptied, open) => {
	it("does not show the answer that comes before the typing pause is over", async () => {
		const { fill, empty, answer, shown } = open();
		fill();
		await pass(TYPING_STOPS);
		empty();
		await soon(() => settle[0].answer(answer));

		expect(shown()).toBeNull();
	});

	it("does not say either that the question failed", async () => {
		const { fill, empty } = open();
		fill();
		await pass(TYPING_STOPS);
		empty();
		await soon(() => settle[0].fail(new Error("Too late.")));

		expect(server.showError).not.toHaveBeenCalled();
	});

	it("drops the result on screen at once and asks nothing more", async () => {
		const { fill, empty, answer, shown } = open();
		fill();
		await pass(TYPING_STOPS);
		await soon(() => settle[0].answer(answer));
		expect(shown()).not.toBeNull();

		empty();
		expect(shown()).toBeNull();
		await pass(10 * TYPING_STOPS);
		expect(settle).toHaveLength(1);
		expect(server.showError).not.toHaveBeenCalled();
	});

	it("does not take the old answer for the one to the question asked after it", async () => {
		const { fill, empty, answer, shown } = open();
		fill();
		await pass(TYPING_STOPS);
		empty();
		fill();
		await pass(TYPING_STOPS);
		expect(settle).toHaveLength(2);
		await soon(() => settle[0].answer(answer));

		expect(shown()).toBeNull();
	});
});
