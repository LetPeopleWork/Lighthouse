import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../tests/flowMetricsFromService";
import {
	february,
	january,
	leafUnit,
	surroundings,
} from "../../../tests/flowMetricsHarness";
import type { DayRange } from "../reads/metricRead";
import { useWithinSleTile } from "./cycleTimes/useWithinSleTile";
import { usePredictabilityTile } from "./predictability/usePredictabilityTile";
import type { ChartView } from "./standAloneChart";
import { useTotalAgeTile } from "./workInProgress/useTotalAgeTile";
import { useWipTile } from "./workInProgress/useWipTile";

vi.mock(
	"../../../services/Api/askGraphQl",
	() => import("../../../tests/flowMetricsFromService"),
);

const comparison = { comparison: { direction: "up", metricLabel: "Before" } };
const trendOf = ({ trend }: ChartView) => trend?.metricLabel;
const listOf = ({ viewData }: ChartView) => viewData?.items.length || undefined;

describe("What a tile shows beside the number it waits for", () => {
	beforeEach(() => {
		// Tells the hook about an answer in the same tick, so that each step sees it.
		notifyManager.setScheduler(queueMicrotask);
		vi.spyOn(console, "error").mockImplementation(() => {});
	});

	const tiles = [
		{
			beside: "trend of the WIP",
			useTile: useWipTile,
			method: "getWipOverviewInfo",
			older: comparison,
			besideOf: trendOf,
		},
		{
			beside: "trend of the total age",
			useTile: useTotalAgeTile,
			method: "getTotalWorkItemAgeInfo",
			older: comparison,
			besideOf: trendOf,
		},
		{
			beside: "trend of the predictability",
			useTile: usePredictabilityTile,
			method: "getPredictabilityScoreInfo",
			older: comparison,
			besideOf: trendOf,
		},
		{
			beside: "list behind the share within the expectation",
			useTile: useWithinSleTile,
			method: "getCycleTimeData",
			older: [{ id: 1, cycleTime: 3 }],
			besideOf: listOf,
		},
	];
	const withoutAnAnswer = [
		{ when: "is on its way", now: () => new Promise<never>(() => {}) },
		{
			when: "cannot be read",
			now: () => Promise.reject(new Error("the server is gone")),
		},
	];

	it.each(
		tiles.flatMap((tile) =>
			withoutAnAnswer.map((missing) => ({ ...tile, ...missing })),
		),
	)(
		"is no older $beside while the one of this range $when",
		async ({ useTile, method, older, besideOf, now }) => {
			flowMetricsComeFrom({
				getInProgressItems: async () => [],
				getTotalWorkItemAge: async () => 8,
				getMultiItemForecastPredictabilityScore: async () => ({
					predictabilityScore: 0.5,
					percentiles: [],
					forecastResults: new Map(),
				}),
				getWithinSleInfo: async () => ({
					verdict: "TooFew",
					closedCount: 2,
					withinCount: 1,
					minimumClosed: 6,
					...comparison,
				}),
				[method]: async (_unit: number, start: Date) =>
					start.getMonth() === 0 ? older : now(),
			});
			const { result, rerender } = renderHook(
				(range: DayRange) => useTile(leafUnit, range),
				{ wrapper: surroundings(), initialProps: january },
			);
			await actAndSettle(() => {});
			expect(besideOf(result.current)).toBeDefined();

			await actAndSettle(() => rerender(february));

			expect(result.current.status).toBe("ready");
			expect(besideOf(result.current)).toBeUndefined();
		},
	);

	it("stays the older one while the tile itself is on its way, dimmed with it", async () => {
		let answers = true;
		const whileItAnswers = <V>(answer: V) =>
			answers ? Promise.resolve(answer) : new Promise<never>(() => {});
		flowMetricsComeFrom({
			getInProgressItems: () => whileItAnswers([]),
			getWipOverviewInfo: () => whileItAnswers(comparison),
		});
		const { result, rerender } = renderHook(
			(range: DayRange) => useWipTile(leafUnit, range),
			{ wrapper: surroundings(), initialProps: january },
		);
		await actAndSettle(() => {});

		answers = false;
		await actAndSettle(() => rerender(february));

		expect(result.current).toMatchObject({
			status: "loading",
			hasContentToDim: true,
			trend: { metricLabel: "Before" },
		});
	});
});
