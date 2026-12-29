import { describe, expect, it } from "vitest";
import type { LargeChartKey } from "../../../flow-metrics";
import { chartNamed } from "./reportCharts";

describe("the name a report is stored with for a chart", () => {
	// Stored reports hold these names: a changed one would leave its sections out, a swapped one would draw another chart.
	it.each<[string, LargeChartKey]>([
		["cycle-time-scatterplot", "cycleScatter"],
		["work-item-aging", "aging"],
		["throughput", "throughput"],
		["work-in-progress-over-time", "wipOverTime"],
		["total-work-item-age-over-time", "totalWorkItemAgeOverTime"],
		["arrivals", "arrivals"],
		["cumulative-flow", "stacked"],
		["load-balance-matrix", "loadBalanceMatrix"],
		["time-per-state", "stateTimeCumulative"],
		["blocked-over-time", "blockedCountHistory"],
		["predictability-score", "predictabilityScoreDetails"],
		["percentiles-over-time", "percentilesOverTime"],
		["within-sle-over-time", "withinSleOverTime"],
		["process-behaviour-over-time", "pbcOverTime"],
		["throughput-process-behaviour", "throughputPbc"],
		["arrivals-process-behaviour", "arrivalsPbc"],
		["work-in-progress-process-behaviour", "wipPbc"],
		["total-work-item-age-process-behaviour", "totalWorkItemAgePbc"],
		["cycle-time-process-behaviour", "cycleTimePbc"],
		["feature-size-process-behaviour", "featureSizePbc"],
		["work-distribution", "workDistribution"],
		["feature-size", "featureSize"],
		["estimation-vs-cycle-time", "estimationVsCycleTime"],
	])("%s stands for %s", (name, chart) => {
		expect(chartNamed(name)).toBe(chart);
	});
});
