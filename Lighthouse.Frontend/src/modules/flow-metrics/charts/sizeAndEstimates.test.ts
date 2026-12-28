import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ChartUnit } from "./chartUnit";
import {
	useEstimationChart,
	useIsEstimationChartPlaced,
} from "./estimation/useEstimationChart";
import {
	useFeatureSizeChart,
	useFeatureSizePercentilesTile,
} from "./featureSize/useFeatureSizeCharts";
import { useWorkDistributionChart } from "./workDistribution/useWorkDistributionChart";

const answers = new Map<string, unknown>();
const failed = new Set<string>();

vi.mock("../reads/useMetricRead", () => ({
	useMetricRead: ({ name }: { name: string }) => ({
		answer: answers.get(name) ?? null,
		progress: {
			isPending: false,
			isError: failed.has(name),
			isPlaceholderData: false,
			data: answers.get(name),
		},
	}),
}));
vi.mock("../../../pages/Common/MetricsView/useRagTerms", () => ({
	useRagTerms: () => ({
		workItems: "Tasks",
		features: "Goals",
		feature: "Goal",
		workItem: "Task",
	}),
}));

const unit = { level: 3, number: 12 } as ChartUnit;
const range = { from: "2026-09-22", to: "2026-09-30" };
const item = (id: number, stateCategory = "Done", size = 0) => ({
	id,
	stateCategory,
	size,
	parentWorkItemReference: "",
});
const idsOf = (items: readonly { id: number }[] | undefined) =>
	items?.map(({ id }) => id);
const listOf = (chart: typeof useFeatureSizeChart) =>
	renderHook(() => chart(unit, range)).result.current.viewData;

beforeEach(() => {
	answers.clear();
	failed.clear();
});

describe("The lists behind the charts of size and estimates", () => {
	it("hold every Feature of the size chart, and for the percentiles only the sized, finished ones", () => {
		answers.set("featureSizes", {
			features: [item(1, "Done", 5), item(2, "Done", 0), item(3, "Doing", 8)],
			percentiles: [],
			hiddenCount: 2,
			comparison: { percentiles: [], comparison: undefined },
		});

		const sizes = listOf(useFeatureSizeChart);
		const percentiles = listOf(useFeatureSizePercentilesTile);

		expect(idsOf(sizes?.items)).toEqual([1, 2, 3]);
		expect(sizes).toMatchObject({
			title: "Goals",
			context: "featureSize",
			hiddenCount: 2,
		});
		expect(idsOf(percentiles?.items)).toEqual([1]);
		expect(percentiles).toMatchObject({
			title: "Closed Goals",
			context: "featureSize",
		});
	});

	it("hold each item an estimate point names, and skip one the answer does not bring", () => {
		answers.set("estimateAgainstCycleTime", {
			status: "Ready",
			items: [item(1), item(2)],
			dataPoints: [
				{ workItemIds: [1, 99], estimationNumericValue: 3, cycleTime: 4 },
				{ workItemIds: [2], estimationNumericValue: 5, cycleTime: 8 },
			],
		});

		const list = listOf(useEstimationChart);

		expect(idsOf(list?.items)).toEqual([1, 2]);
		expect(list).toMatchObject({
			title: "Tasks with Estimates",
			context: "estimation",
		});
	});

	it("hold the closed items of the work distribution before those in progress", () => {
		answers.set("closedItems", [item(7)]);
		answers.set("itemsInProgress", [item(1), item(2)]);

		const list = listOf(useWorkDistributionChart);

		expect(idsOf(list?.items)).toEqual([7, 1, 2]);
		expect(list).toMatchObject({
			title: "Tasks Distribution",
			context: "workDistribution",
		});
	});
});

describe("The frame of the estimate chart on the Metrics tab", () => {
	const isPlaced = () =>
		renderHook(() => useIsEstimationChartPlaced(unit, range, true)).result
			.current;

	it("is held back until the unit is known to keep estimates, and put up to say they could not be loaded", () => {
		expect(isPlaced()).toBe(false);
		answers.set("estimateAgainstCycleTime", { status: "NotConfigured" });
		expect(isPlaced()).toBe(false);
		answers.set("estimateAgainstCycleTime", { status: "NoData" });
		expect(isPlaced()).toBe(true);
		answers.clear();
		failed.add("estimateAgainstCycleTime");
		expect(isPlaced()).toBe(true);
	});
});
