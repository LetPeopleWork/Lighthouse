import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { ForecastPredictabilityScore } from "../../../models/Forecasts/ForecastPredictabilityScore";
import { RunChartData } from "../../../models/Metrics/RunChartData";
import { actAndSettle } from "../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../tests/flowMetricsFromService";
import {
	february,
	january,
	leafUnit,
	surroundings,
} from "../../../tests/flowMetricsHarness";
import { useAgingChart } from "./aging/useAgingChart";
import { useWorkItemAgePercentilesTile } from "./aging/useWorkItemAgePercentilesTile";
import { useCycleTimeScatterplotWithChoices } from "./cycleTimes/CycleTimeScatterplot";
import { useCycleTimePercentilesTile } from "./cycleTimes/useCycleTimePercentilesTile";
import { useWithinSleTile } from "./cycleTimes/useWithinSleTile";
import { usePredictabilityChart } from "./predictability/usePredictabilityChart";
import { usePredictabilityTile } from "./predictability/usePredictabilityTile";
import { useFlowDiagram } from "./workInProgress/useFlowDiagram";
import { useStaleTile } from "./workInProgress/useStaleTile";
import { useTotalAgeOverTimeChart } from "./workInProgress/useTotalAgeOverTimeChart";
import { useTotalAgeTile } from "./workInProgress/useTotalAgeTile";
import { useWipTile } from "./workInProgress/useWipTile";
import { useWorkInProgressChart } from "./workInProgress/useWorkInProgressChart";

vi.mock(
	"../../../services/Api/askGraphQl",
	() => import("../../../tests/flowMetricsFromService"),
);

const runChart = new RunChartData({ 0: [] }, 1, 0);

/** Answers what is asked about January, or the day before it, and leaves every other question open. */
const onlyJanuary =
	(answer: unknown) =>
	(_unit: number, day: Date): Promise<unknown> =>
		day < new Date(2026, 1, 1)
			? Promise.resolve(answer)
			: new Promise(() => {});

beforeEach(() => {
	// Tells the hook about an answer in the same tick, so that each step sees it.
	notifyManager.setScheduler(queueMicrotask);
	flowMetricsComeFrom({
		getWorkInProgressOverTime: onlyJanuary(runChart),
		getArrivals: onlyJanuary(runChart),
		getThroughput: onlyJanuary(runChart),
		getInProgressItems: onlyJanuary([]),
		getTotalWorkItemAge: onlyJanuary(8),
		getWipOverviewInfo: onlyJanuary(null),
		getTotalWorkItemAgeInfo: onlyJanuary(null),
		getMultiItemForecastPredictabilityScore: onlyJanuary(
			new ForecastPredictabilityScore([], 0.4, new Map()),
		),
		getPredictabilityScoreInfo: onlyJanuary(null),
		getCycleTimeData: onlyJanuary([]),
		getCycleTimePercentiles: onlyJanuary([]),
		getCycleTimePercentilesInfo: onlyJanuary(null),
		getCycleTimeOutliers: onlyJanuary(null),
		getWithinSleInfo: onlyJanuary({
			verdict: "NoSle",
			comparison: { direction: "none", metricLabel: "" },
		}),
		getAgeInStatePercentiles: onlyJanuary([]),
		getWorkItemAgePercentiles: onlyJanuary([]),
	});
});

describe("A chart of this slice", () => {
	it.each([
		["WIP over time", useWorkInProgressChart],
		["total age over time", useTotalAgeOverTimeChart],
		["the flow diagram", useFlowDiagram],
		["the WIP tile", useWipTile],
		["the stale items tile", useStaleTile],
		["the total age tile", useTotalAgeTile],
		["the aging chart", useAgingChart],
		["the age percentiles tile", useWorkItemAgePercentilesTile],
		["the scatterplot of Cycle Times", useCycleTimeScatterplotWithChoices],
		["the Cycle Time percentiles tile", useCycleTimePercentilesTile],
		["the share within the expectation", useWithinSleTile],
		["the predictability tile", usePredictabilityTile],
		["the predictability chart", usePredictabilityChart],
	] as const)(
		"%s has nothing to dim on its first load, and the older answer while a new range is on its way",
		async (_name, useChart) => {
			const { result, rerender } = renderHook(
				(range) => useChart(leafUnit, range),
				{ wrapper: surroundings(), initialProps: january },
			);

			expect(result.current.status).toBe("loading");
			expect(result.current.hasContentToDim).toBe(false);
			expect(result.current.body).toBeFalsy();

			await actAndSettle(() => {});
			rerender(february);
			await actAndSettle(() => {});

			expect(result.current.status).toBe("loading");
			expect(result.current.hasContentToDim).toBe(true);
			expect(result.current.body).toBeTruthy();
		},
	);
});
