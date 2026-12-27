import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { RunChartData } from "../../../../models/Metrics/RunChartData";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	january,
	leafUnit,
	surroundings,
	upperUnit,
} from "../../../../tests/flowMetricsHarness";
import { deferred } from "../../../../tests/HeldMetricsService";
import type { ChartUnit } from "../chartUnit";
import { useTotalArrivalsTile } from "../totalArrivals/useTotalArrivalsTile";
import { useTotalThroughputTile } from "../totalThroughput/useTotalThroughputTile";
import { useArrivalsChart } from "./useArrivalsChart";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);

const seriesOf = (total: number, name: string) =>
	new RunChartData({ 0: [{ id: total, name } as never] }, 1, total);
const totalOf = (metricLabel: string) => ({
	total: 5,
	dailyAverage: 0.5,
	comparison: { direction: "up", metricLabel, currentValue: "5" },
});

const answers = {
	getArrivals: seriesOf(9, "Started item"),
	getThroughput: seriesOf(2, "Closed item"),
	getArrivalsInfo: totalOf("Total Arrivals"),
	getThroughputInfo: totalOf("Total Throughput"),
};
type Method = keyof typeof answers;

let held: Record<Method, ReturnType<typeof deferred<unknown>>>;

const theServerAnswers = (...methods: Method[]) =>
	actAndSettle(() => {
		for (const method of methods) held[method].resolve(answers[method]);
	});

const charts = {
	arrivals: useArrivalsChart,
	totalArrivals: useTotalArrivalsTile,
	totalThroughput: useTotalThroughputTile,
};
const open = (chart: keyof typeof charts, unit: ChartUnit = leafUnit) =>
	renderHook(() => charts[chart](unit, january), { wrapper: surroundings() })
		.result;

beforeEach(() => {
	// Tells the hook about an answer in the same tick, so that each step sees it.
	notifyManager.setScheduler(queueMicrotask);
	held = {
		getArrivals: deferred(),
		getThroughput: deferred(),
		getArrivalsInfo: deferred(),
		getThroughputInfo: deferred(),
	};
	flowMetricsComeFrom({
		getArrivals: () => held.getArrivals.promise,
		getThroughput: () => held.getThroughput.promise,
		getArrivalsInfo: () => held.getArrivalsInfo.promise,
		getThroughputInfo: () => held.getThroughputInfo.promise,
	});
});

describe("The arrivals chart", () => {
	it.each([
		["amber", "three days in a row pass without a start", []],
		["green", "those days are blackout days", [0, 1, 2, 3, 4]],
	])(
		"is rated %s when %s, and says its total",
		async (rating, _when, blackoutDays) => {
			const result = open("arrivals");
			const emptyDays = { 0: [], 1: [], 2: [], 3: [], 4: [] };

			await actAndSettle(() => {
				held.getArrivals.resolve(
					new RunChartData(emptyDays, 5, 2, blackoutDays),
				);
				held.getThroughput.resolve(new RunChartData(emptyDays, 5, 2));
			});

			expect(result.current.header?.ragStatus).toBe(rating);
			expect(result.current.body).toMatchObject({
				props: { displayTotal: true },
			});
		},
	);
});

describe("The charts that weigh what was started against what was closed", () => {
	it.each([
		["arrivals", ["getArrivals"], "getThroughput"],
		["totalArrivals", ["getArrivals", "getThroughput"], "getArrivalsInfo"],
		["totalArrivals", ["getArrivalsInfo", "getThroughput"], "getArrivals"],
		["totalThroughput", ["getThroughputInfo", "getThroughput"], "getArrivals"],
	] as const)(
		"%s waits for every answer it needs: with %j it still lacks %s",
		async (chart, first, last) => {
			const result = open(chart);

			await theServerAnswers(...first);
			expect(result.current).toMatchObject({
				status: "loading",
				hasContentToDim: false,
			});
			expect(result.current.body).toBeFalsy();

			await theServerAnswers(last);
			expect(result.current).toMatchObject({
				status: "ready",
				hasContentToDim: true,
			});
			expect(result.current.body).toBeTruthy();
		},
	);

	it.each([
		[
			"arrivals",
			leafUnit,
			"Stories Started",
			"arrivals",
			"team",
			"Started item",
		],
		[
			"totalArrivals",
			leafUnit,
			"Stories Started",
			"arrivals",
			"team",
			"Started item",
		],
		[
			"totalThroughput",
			upperUnit,
			"Stories Completed",
			"closedItems",
			"portfolio",
			"Closed item",
		],
	] as const)(
		"%s lists the items it counts",
		async (chart, unit, title, context, ownerKind, name) => {
			const result = open(chart, unit);

			await theServerAnswers(...(Object.keys(answers) as Method[]));

			expect(result.current.viewData).toMatchObject({
				title,
				context,
				ownerKind,
				items: [{ name }],
			});
		},
	);

	it.each(["arrivals", "totalArrivals", "totalThroughput"] as const)(
		"%s offers an empty list when nothing was started or closed",
		async (chart) => {
			const result = open(chart);
			const nothing = new RunChartData({}, 0, 0);

			await actAndSettle(() => {
				held.getArrivals.resolve(nothing);
				held.getThroughput.resolve(nothing);
			});

			expect(result.current.viewData).toMatchObject({ items: [] });
		},
	);

	it.each([
		["totalArrivals", "Total Arrivals"],
		["totalThroughput", "Total Throughput"],
	] as const)(
		"%s shows how it compares to the period before",
		async (tile, label) => {
			const result = open(tile);

			await theServerAnswers(...(Object.keys(answers) as Method[]));

			expect(result.current.trend).toMatchObject({
				direction: "up",
				metricLabel: label,
				currentValue: "5",
			});
		},
	);

	it.each(["arrivals", "totalArrivals", "totalThroughput"] as const)(
		"%s is rated by both totals, and by the limit the unit sets",
		async (chart) => {
			const rated = open(chart);
			const unlimited = open(chart, { ...leafUnit, wipLimit: undefined });

			await theServerAnswers(...(Object.keys(answers) as Method[]));

			expect(rated.current.header?.tipText).toContain(
				"Started (9) exceeds closed (2)",
			);
			expect(unlimited.current.header?.tipText).toBe(
				"Define System WIP Limit in settings.",
			);
		},
	);

	it.each([
		["totalArrivals", "getArrivalsInfo", "Error fetching arrivals info:"],
		["totalThroughput", "getThroughputInfo", "Error fetching throughput info:"],
		["arrivals", "getArrivals", "Error fetching arrivals data:"],
		["arrivals", "getThroughput", "Error getting throughput:"],
	] as const)(
		"%s says when %s fails, and why in the console",
		async (chart, failing, message) => {
			const logged = vi.spyOn(console, "error").mockImplementation(() => {});
			const failure = new Error("the server is gone");
			const result = open(chart);

			await actAndSettle(() => held[failing].reject(failure));

			expect(result.current.status).toBe("error");
			expect(logged).toHaveBeenCalledExactlyOnceWith(message, failure);
			logged.mockRestore();
		},
	);
});
