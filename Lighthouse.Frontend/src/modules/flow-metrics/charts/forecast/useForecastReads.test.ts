import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { leafUnit, surroundings } from "../../../../tests/flowMetricsHarness";
import type { BacktestResult } from "../../../forecasting/backtest/BacktestResult";
import { useThroughputOfBacktest } from "./useForecastReads";

type Asked = { readonly from: string; readonly view: string };

const server = vi.hoisted(() => ({
	ask: vi.fn<(document: unknown, asked: Asked) => Promise<unknown>>(),
}));

vi.mock("../../../../services/Api/askGraphQl", () => ({
	askGraphQl: server.ask,
}));

const backtest = {
	historicalStartDate: new Date(2026, 0, 1),
	historicalEndDate: new Date(2026, 0, 31),
	startDate: new Date(2026, 1, 1),
	endDate: new Date(2026, 1, 28),
} as BacktestResult;

const throughput = (total: number) => ({
	unit: {
		flowMetrics: {
			throughput: { total, days: [], items: [], blackoutDays: [] },
		},
	},
});

const historicalFrom = "2026-01-01";
const onItsWay = () => new Promise<unknown>(() => {});
const failing = () => Promise.reject(new Error("The server said no."));

const open = async (
	answerOf: (asked: Asked) => Promise<unknown>,
	isFiltered = false,
) => {
	server.ask.mockReset();
	server.ask.mockImplementation((_document, asked) => answerOf(asked));
	const { result } = renderHook(
		() => useThroughputOfBacktest(leafUnit, backtest, isFiltered),
		{ wrapper: surroundings() },
	);
	await actAndSettle(() => {});
	return result.current;
};

beforeEach(() => {
	notifyManager.setScheduler(queueMicrotask);
	vi.spyOn(console, "error").mockImplementation(() => {});
});

describe("The Throughput of both periods of a backtest", () => {
	it("is shown once both answers are there", async () => {
		const shown = await open(async ({ from }) =>
			throughput(from === historicalFrom ? 7 : 3),
		);

		expect(shown.historical?.total).toBe(7);
		expect(shown.actual?.total).toBe(3);
		expect(shown.isLoading).toBe(false);
		expect(shown.errorMessage).toBeNull();
	});

	it.each([
		["historical", true],
		["actual", false],
	])(
		"shows neither period while the %s one is on its way",
		async (_period, isHistoricalLate) => {
			const shown = await open(({ from }) =>
				(from === historicalFrom) === isHistoricalLate
					? onItsWay()
					: Promise.resolve(throughput(3)),
			);

			expect(shown).toEqual({
				historical: null,
				actual: null,
				isLoading: true,
				errorMessage: null,
			});
		},
	);

	it.each([
		["historical", true],
		["actual", false],
	])(
		"fails as a whole when only the %s one cannot be loaded",
		async (_period, isHistoricalBroken) => {
			const shown = await open(({ from }) =>
				(from === historicalFrom) === isHistoricalBroken
					? failing()
					: Promise.resolve(throughput(3)),
			);

			expect(shown).toEqual({
				historical: null,
				actual: null,
				isLoading: false,
				errorMessage: "The server said no.",
			});
		},
	);

	it.each([
		[false, "UNFILTERED"],
		[true, "FILTERED"],
	])(
		"asks with the filter on: %s for the %s view",
		async (isFiltered, view) => {
			await open(async () => throughput(1), isFiltered);

			expect(server.ask.mock.calls.map(([, asked]) => asked.view)).toEqual([
				view,
				view,
			]);
		},
	);
});
