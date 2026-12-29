import { act, renderHook } from "@testing-library/react";
import type dayjs from "dayjs";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { Team } from "../../../models/Team/Team";
import { useBacktest } from "./useBacktest";

const ask = vi.hoisted(() => vi.fn(() => new Promise(() => {})));

vi.mock("../reads/backtestRead", () => ({ askBacktest: ask }));
vi.mock(
	"../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler",
	() => ({ useErrorSnackbar: () => ({ showError: vi.fn() }) }),
);

const unit = (id: number, usesFixedDates: boolean) => {
	const built = new Team();
	built.id = id;
	built.useFixedDatesForThroughput = usesFixedDates;
	built.throughputStartDate = new Date(2026, 5, 1);
	built.throughputEndDate = new Date(2026, 7, 15);
	return built;
};

const dayOf = (value: dayjs.Dayjs | null) => value?.format("YYYY-MM-DD");

describe("The form of the backtest before and after a change of unit", () => {
	beforeEach(() => {
		vi.useFakeTimers({ now: new Date(2026, 9, 2, 12) });
		ask.mockClear();
	});
	afterEach(() => {
		vi.useRealTimers();
	});

	it("starts with an empty window and a history from 90 to 60 days ago", () => {
		const rolling = unit(7, false);
		const { result } = renderHook(() => useBacktest(rolling, false));

		expect(result.current.historicalMode).toBe("rolling");
		expect(result.current.historicalWindowDays).toBe("");
		expect(dayOf(result.current.historicalFixedStartDate)).toBe("2026-07-04");
		expect(dayOf(result.current.historicalFixedEndDate)).toBe("2026-08-03");
	});

	it("takes the way of looking back of the unit the page shows", () => {
		const [fixed, rolling] = [unit(7, true), unit(8, false)];
		const { result, rerender } = renderHook(
			(shown: Team) => useBacktest(shown, false),
			{ initialProps: rolling },
		);

		rerender(fixed);
		expect(result.current.historicalMode).toBe("dateRange");
		expect(dayOf(result.current.historicalFixedStartDate)).toBe("2026-06-01");
		expect(dayOf(result.current.historicalFixedEndDate)).toBe("2026-08-15");

		rerender(rolling);
		expect(result.current.historicalMode).toBe("rolling");
	});

	it.each([
		{ name: "emptied", days: "" as const },
		{ name: "set to no days", days: 0 },
	])("asks nothing once the window is $name", async ({ days }) => {
		const rolling = unit(7, false);
		const { result } = renderHook(() => useBacktest(rolling, false));

		act(() => {
			result.current.onHistoricalWindowDaysChange(days);
			result.current.onInputChange(true);
		});
		await act(() => vi.advanceTimersByTimeAsync(1000));

		expect(ask).not.toHaveBeenCalled();
	});
});
