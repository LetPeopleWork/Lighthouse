import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ChartUnit } from "./chartUnit";
import {
	useEstimationChart,
	useIsEstimationChartPlaced,
} from "./estimation/useEstimationChart";
import {
	featureSizeChartReads,
	useFeatureSizeChart,
	useFeatureSizePercentilesTile,
} from "./featureSize/useFeatureSizeCharts";
import { useWorkDistributionChart } from "./workDistribution/useWorkDistributionChart";

const answers = new Map<string, unknown>();
const failed = new Set<string>();
/** The reads whose answer is still the one of the range before. */
const earlier = new Set<string>();

vi.mock("../reads/useMetricRead", () => ({
	useMetricRead: ({ name }: { name: string }) => ({
		answer: answers.get(name) ?? null,
		progress: {
			isPending: false,
			isError: failed.has(name),
			isPlaceholderData: earlier.has(name),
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
	earlier.clear();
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

describe("What the charts of size and estimates ask and show", () => {
	it.each([
		["the lowest level", 1, ["featureSizes"]],
		["a level above", 3, ["featureSizes", "sizeAgainstEstimate"]],
	])(
		"asks for estimates of a size chart only where %s has them",
		(_on, level, names) => {
			expect(featureSizeChartReads({ level }).map(({ name }) => name)).toEqual(
				names,
			);
		},
	);

	it.each([
		["size percentile", useFeatureSizePercentilesTile, "featureSizes"],
		["estimate", useEstimationChart, "estimateAgainstCycleTime"],
	])(
		"has something to dim on the %s chart only once an answer is there",
		(_chart, useChart, name) => {
			const hasContent = () =>
				renderHook(() => useChart(unit, range)).result.current.hasContentToDim;

			expect(hasContent()).toBe(false);
			answers.set(name, {
				status: "NoData",
				features: [],
				items: [],
				dataPoints: [],
				percentiles: [],
				hiddenCount: 0,
				comparison: { percentiles: [], comparison: undefined },
			});
			expect(hasContent()).toBe(true);
		},
	);

	it("rates a Feature that has not been started against the percentiles", () => {
		answers.set("featureSizes", {
			features: [item(1, "ToDo", 9)],
			percentiles: [{ percentile: 85, value: 5 }],
			hiddenCount: 0,
			comparison: { percentiles: [], comparison: undefined },
		});

		const { result } = renderHook(() => useFeatureSizeChart(unit, range));

		expect(result.current.header?.ragStatus).toBe("red");
	});

	it("does not count an item without a parent as one more parent", () => {
		answers.set(
			"closedItems",
			Array.from({ length: 10 }, (_, index) => ({
				...item(index + 1),
				parentWorkItemReference: index === 0 ? "" : "F-1",
			})),
		);

		const { result } = renderHook(() =>
			useWorkDistributionChart({ ...unit, featureWip: 1 }, range),
		);

		expect(result.current.header?.ragStatus).toBe("green");
	});
});

describe("The rating of the work distribution", () => {
	it.each([
		["green when every item is linked to a parent", ["F-1", "F-1"], "green"],
		["red when one of four items is not", ["F-1", ""], "red"],
		["green when there are no items", null, "green"],
	])("is %s", (_when, parents, rating) => {
		const linkedTo = (ids: number[], references: string[]) =>
			ids.map((id, index) => ({
				...item(id),
				parentWorkItemReference: references[index],
			}));
		answers.set("closedItems", parents ? linkedTo([1, 2], ["F-1", "F-1"]) : []);
		answers.set("itemsInProgress", parents ? linkedTo([3, 4], parents) : []);

		const { result } = renderHook(() =>
			useWorkDistributionChart({ ...unit, featureWip: 2 }, range),
		);

		expect(result.current.header?.ragStatus).toBe(rating);
	});
});

describe("The rating of the estimate chart", () => {
	it.each([
		["red when bigger estimates took shorter", [2, 20, 1, 25], "red"],
		["green when bigger estimates took longer", [25, 1, 20, 2], "green"],
	])("is %s", (_when, cycleTimes, rating) => {
		const estimates = [10, 1, 8, 2];
		answers.set("estimateAgainstCycleTime", {
			status: "Ready",
			items: [],
			dataPoints: estimates.map((estimationNumericValue, index) => ({
				workItemIds: [index + 1],
				estimationNumericValue,
				cycleTime: cycleTimes[index],
			})),
		});

		const { result } = renderHook(() => useEstimationChart(unit, range));

		expect(result.current.header?.ragStatus).toBe(rating);
	});
});

describe("The Features left out of the size chart", () => {
	it.each([
		["are unknown on the lowest level while a new range is loading", 1, null],
		["stay at the number answered on a level above", 3, 2],
	])("%s", (_name, level, leftOut) => {
		answers.set("featureSizes", {
			features: [],
			percentiles: [],
			hiddenCount: 2,
			comparison: { percentiles: [], comparison: undefined },
		});
		answers.set("sizeAgainstEstimate", { status: "NotConfigured" });
		earlier.add("featureSizes");

		const { result } = renderHook(() =>
			useFeatureSizeChart({ ...unit, level }, range),
		);

		expect(result.current.body).toMatchObject({
			props: { hiddenCount: leftOut },
		});
	});
});

describe("The ratings of the size charts for a reader who may not open every Feature", () => {
	const percentiles = [{ percentile: 85, value: 12 }];
	const answered = (...features: ReturnType<typeof item>[]) =>
		answers.set("featureSizes", {
			features,
			percentiles,
			hiddenCount: 2,
			comparison: { percentiles, comparison: undefined },
		});
	const open = [item(1, "Done", 3), item(2, "Done", 5), item(3, "Doing", 4)];

	it.each([
		["useFeatureSizeChart", useFeatureSizeChart],
		["useFeatureSizePercentilesTile", useFeatureSizePercentilesTile],
	])("%s judges only the Features answered", (_name, chart) => {
		answered(...open);
		const within = renderHook(() => chart(unit, range)).result.current;
		expect(within.status).toBe("ready");
		expect(within.header?.tipText).toContain(
			"All active Goals are within the expected size range",
		);

		answered(...open, item(4, "Doing", 40));
		const larger = renderHook(() => chart(unit, range)).result.current;
		expect(larger.header?.tipText).toContain("exceed the 85th percentile");
	});

	it("lists only the finished ones behind the percentiles, without a number left out", () => {
		answered(...open);

		const list = listOf(useFeatureSizePercentilesTile);

		expect(idsOf(list?.items)).toEqual([1, 2]);
		expect(list?.hiddenCount).toBeUndefined();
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
