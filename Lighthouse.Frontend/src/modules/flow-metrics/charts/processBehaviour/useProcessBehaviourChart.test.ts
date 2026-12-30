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
import {
	processBehaviourWidgets,
	useProcessBehaviourChart,
} from "./useProcessBehaviourChart";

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

describe("The list behind the filtered throughput process behaviour chart", () => {
	it("holds what the filtered chart draws, not everything that was closed", async () => {
		flowMetricsComeFrom({
			getProcessBehaviour: (
				_unit: number,
				_from: Date,
				_to: Date,
				_metric: string,
				view?: string,
			) => answerTo(view ? [2] : [1, 2])(),
		});

		const { result } = await open("THROUGHPUT", leafUnit, true);

		expect(listedIds(result.current.viewData?.items)).toEqual([2]);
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

type Drawn = {
	readonly title: string;
	readonly noDataText?: string;
	readonly data: unknown;
	readonly filterToggle?: { readonly props: { readonly isPremium: boolean } };
};

const drawnBy = (view: { body: unknown }) =>
	(view.body as { props: Drawn }).props;

describe("What a process behaviour chart is drawn with", () => {
	it.each([
		["THROUGHPUT", "Throughput", "throughputPbc"],
		["ARRIVALS", "Arrivals", "arrivalsPbc"],
		["WORK_IN_PROGRESS", "Work In Progress", "wipPbc"],
		["TOTAL_WORK_ITEM_AGE", "Total Work Item Age", "totalWorkItemAgePbc"],
		["CYCLE_TIME", "Cycle Time", "cycleTimePbc"],
		["FEATURE_SIZE", "Features Size", "featureSizePbc"],
	] as const)(
		"of %s is titled %s and framed as %s",
		async (metric, title, widgetKey) => {
			flowMetricsComeFrom({ getProcessBehaviour: answerTo([1]) });

			const { result } = await open(metric, upperUnit);

			expect(drawnBy(result.current).title).toBe(title);
			expect(processBehaviourWidgets[metric].widgetKey).toBe(widgetKey);
		},
	);

	it("offers the forecast filter on the Throughput alone, and not as premium before the licence is known", async () => {
		flowMetricsComeFrom({ getProcessBehaviour: answerTo([1]) });

		const throughput = await open("THROUGHPUT", leafUnit);
		const arrivals = await open("ARRIVALS", leafUnit);

		const toggle = drawnBy(throughput.result.current).filterToggle;
		expect(toggle?.props.isPremium).toBe(false);
		expect(drawnBy(arrivals.result.current).filterToggle).toBeUndefined();
		expect(drawnBy(arrivals.result.current).noDataText).toBeUndefined();
	});

	it("asks no filtered answer for a chart the filter does not count for", async () => {
		const asked = vi.fn(async (..._question: unknown[]) => ({
			...chart(),
			items: [row(1)],
		}));
		flowMetricsComeFrom({ getProcessBehaviour: asked });

		await open("ARRIVALS", leafUnit, true);

		expect(asked.mock.calls.map((question) => question[4])).not.toContain(
			"filtered",
		);
	});

	it("has nothing to dim and lists nothing before the first answer", async () => {
		flowMetricsComeFrom({
			getProcessBehaviour: () => new Promise(() => {}),
		});

		const { result } = await open("THROUGHPUT", leafUnit);

		expect(result.current.status).toBe("loading");
		expect(result.current.hasContentToDim).toBe(false);
		expect(result.current.viewData?.items).toEqual([]);
	});

	it("says for a level without the metric that nothing is sized, over a chart with no point", async () => {
		flowMetricsComeFrom({ getProcessBehaviour: answerTo([1]) });

		const { result } = await open("FEATURE_SIZE", leafUnit);

		expect(result.current.hasContentToDim).toBe(false);
		expect(drawnBy(result.current).noDataText).toBeTruthy();
		expect(drawnBy(result.current).data).toMatchObject({
			status: "Ready",
			statusReason: "",
			xAxisKind: "Date",
			baselineConfigured: false,
			dataPoints: [],
		});
	});
});
