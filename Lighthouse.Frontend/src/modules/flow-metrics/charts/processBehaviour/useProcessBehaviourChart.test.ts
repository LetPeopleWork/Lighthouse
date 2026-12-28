import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	january,
	leafUnit,
	surroundings,
	upperUnit,
} from "../../../../tests/flowMetricsHarness";
import type { ChartUnit } from "../chartUnit";
import { useProcessBehaviourChart } from "./useProcessBehaviourChart";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);

type Metric = Parameters<typeof useProcessBehaviourChart>[2]["metric"];

const chart = (cause = "NONE", yValue = 3) => ({
	status: "READY",
	statusReason: "",
	xAxisKind: "DATE",
	average: 2,
	upperNaturalProcessLimit: 5,
	lowerNaturalProcessLimit: 0,
	baselineConfigured: true,
	points: [
		{
			xValue: "2026-01-01",
			yValue,
			specialCauses: [cause],
			itemIds: [1],
			isBlackout: false,
		},
	],
});

const row = (id: number) => ({
	id,
	name: `Item ${id}`,
	referenceId: `ZEN-${id}`,
	url: null,
	state: "Done",
	stateCategory: "DONE",
	type: "Feature",
	startedDate: null,
	closedDate: null,
	cycleTime: 1,
	workItemAge: 0,
	parentWorkItemReference: "",
	isBlocked: false,
});

const answerTo =
	(items: number[], cause?: string) =>
	async (..._asked: unknown[]) => ({
		...chart(cause),
		items: items.map(row),
	});

const open = async (metric: Metric, unit: ChartUnit, filtered = false) => {
	const hook = renderHook(
		(chosen: boolean) =>
			useProcessBehaviourChart(unit, january, {
				metric,
				filtered: chosen,
				onFilteredChange: () => {},
			}),
		{ wrapper: surroundings(), initialProps: filtered },
	);
	await actAndSettle(() => {});
	return hook;
};

const listedIds = (items: readonly { id: number }[] | undefined) =>
	(items ?? []).map(({ id }) => id);

beforeEach(() => {
	// Tells the hook about an answer in the same tick, so that each step sees it.
	notifyManager.setScheduler(queueMicrotask);
});

describe("The list behind a process behaviour chart", () => {
	it.each([
		["THROUGHPUT", "closedItems", undefined, undefined],
		["ARRIVALS", "arrivals", undefined, undefined],
		["WORK_IN_PROGRESS", "inProgress", new Date(2026, 0, 10), undefined],
		["TOTAL_WORK_ITEM_AGE", "inProgress", new Date(2026, 0, 10), undefined],
		["CYCLE_TIME", "closedItems", undefined, 8],
		["FEATURE_SIZE", "featureSize", undefined, undefined],
	] as const)("of %s is opened as %s", async (metric, context, ageOn, sle) => {
		flowMetricsComeFrom({ getProcessBehaviour: answerTo([1]) });

		const { result } = await open(metric, {
			...upperUnit,
			sle: { percentile: 85, value: 8 },
		});

		expect(result.current.viewData).toMatchObject({
			context,
			ownerKind: "portfolio",
		});
		expect(result.current.viewData?.title).toBeTruthy();
		expect(result.current.viewData?.ageOn).toEqual(ageOn);
		expect(result.current.viewData?.sle).toBe(sle);
	});

	it("holds each item once, however often the answer names it", async () => {
		flowMetricsComeFrom({ getProcessBehaviour: answerTo([1, 2, 1]) });

		const { result } = await open("WORK_IN_PROGRESS", leafUnit);

		expect(listedIds(result.current.viewData?.items)).toEqual([1, 2]);
	});

	it("of the Feature size holds what the chart draws, not the open or unsized Features of the size chart", async () => {
		const sizeChart = vi.fn(async () => [row(1), row(2), row(3)]);
		flowMetricsComeFrom({
			getAllFeaturesForSizeChart: sizeChart,
			getProcessBehaviour: answerTo([1]),
		});

		const { result } = await open("FEATURE_SIZE", upperUnit);

		expect(listedIds(result.current.viewData?.items)).toEqual([1]);
		expect(sizeChart).not.toHaveBeenCalled();
	});
});

describe("A process behaviour chart", () => {
	it.each([
		["NONE", "green"],
		["MODERATE_CHANGE", "amber"],
		["LARGE_CHANGE", "red"],
	])("with a signal of %s rates itself %s", async (cause, rating) => {
		flowMetricsComeFrom({ getProcessBehaviour: answerTo([1], cause) });

		const { result } = await open("THROUGHPUT", leafUnit);

		expect(result.current.status).toBe("ready");
		expect(result.current.header?.ragStatus).toBe(rating);
	});

	it("tells a metric the level does not have from an answer without a point", async () => {
		const asked = vi.fn(async () => ({ ...chart(), points: [], items: [] }));
		flowMetricsComeFrom({ getProcessBehaviour: asked });

		const lowest = await open("FEATURE_SIZE", leafUnit);
		expect(asked).not.toHaveBeenCalled();
		expect(lowest.result.current.status).toBe("ready");
		expect(lowest.result.current.header).toBeUndefined();

		const empty = await open("THROUGHPUT", leafUnit);
		expect(empty.result.current.header).toBeDefined();
	});

	it("keeps the unfiltered answer, not as ready, while the filtered one is on its way", async () => {
		flowMetricsComeFrom({
			getProcessBehaviour: (
				_unit: number,
				_from: Date,
				_to: Date,
				_metric: string,
				view?: string,
			) => (view ? new Promise(() => {}) : answerTo([1])()),
		});
		const { result, rerender } = await open("THROUGHPUT", leafUnit);

		rerender(true);
		await actAndSettle(() => {});

		expect(result.current.status).toBe("loading");
		expect(result.current.hasContentToDim).toBe(true);
	});

	it("says it could not be loaded when the list behind it fails", async () => {
		flowMetricsComeFrom({
			getProcessBehaviour: (
				_unit: number,
				_from: Date,
				_to: Date,
				_metric: string,
				_view: undefined,
				part: string,
			) =>
				part === "items" ? Promise.reject(new Error("down")) : answerTo([1])(),
		});

		const { result } = await open("ARRIVALS", leafUnit);

		expect(result.current.status).toBe("error");
	});
});
