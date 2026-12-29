import { act, renderHook } from "@testing-library/react";
import dayjs from "dayjs";
import { createElement, type ReactNode } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ErrorSnackbarContext } from "../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { useManualForecast } from "./manual/useManualForecast";
import { useNewItemForecast } from "./new-items/useNewItemForecast";

const server = vi.hoisted(() => ({
	ask: vi.fn<(document: unknown, variables: object) => Promise<unknown>>(),
	showError: vi.fn(),
	report: vi.fn(),
}));

vi.mock("../../services/Api/askGraphQl", () => ({ askGraphQl: server.ask }));
vi.mock("../../services/UsageData/usageDataReporter", () => ({
	useUsageDataReporter: () => server.report,
}));

const unit = { level: 1, number: 7 };
const inTheApp = ({ children }: { children: ReactNode }) =>
	createElement(
		ErrorSnackbarContext.Provider,
		{ value: { showError: server.showError } },
		children,
	);
const onceTheTypingStops = () =>
	act(async () => {
		await vi.advanceTimersByTimeAsync(300);
	});

beforeEach(() => {
	vi.useFakeTimers({ now: new Date(2026, 9, 2, 9) });
	server.showError.mockReset();
	server.ask.mockReset();
	server.ask.mockReturnValue(new Promise(() => {}));
});
afterEach(() => {
	vi.useRealTimers();
});

describe("The manual forecast sends", () => {
	it.each([
		[
			"what the unit's settings say",
			"without a forecast filter",
			false,
			true,
			"AS_CONFIGURED",
		],
		["the filter on", "while the reader keeps it", true, true, "ON"],
		["the filter off", "once the reader switched it off", true, false, "OFF"],
	])("%s %s", async (_sent, _when, hasFilter, applied, filter) => {
		const { result } = renderHook(() => useManualForecast(unit, hasFilter), {
			wrapper: inTheApp,
		});
		act(() => {
			result.current.onRemainingItemsChange(12);
			result.current.onApplyFilterOverrideChange(applied);
		});
		await onceTheTypingStops();

		expect(server.ask.mock.calls.map(([, variables]) => variables)).toEqual([
			expect.objectContaining({ filter }),
		]);
	});
});

describe("The forecast of new items", () => {
	it("asks the reader to try again while a day is only half typed", async () => {
		const { result } = renderHook(() => useNewItemForecast(unit), {
			wrapper: inTheApp,
		});
		act(() => {
			result.current.onWorkItemTypesChange(["Bug"]);
			result.current.onTargetDateChange(dayjs(new Date(Number.NaN)));
		});
		await onceTheTypingStops();

		expect(server.showError.mock.calls).toEqual([
			["Failed to run new item forecast. Please try again."],
		]);
	});
});
