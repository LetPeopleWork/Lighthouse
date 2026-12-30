import { notifyManager, QueryClient } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import type { ReactElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { RunChartData } from "../../../../models/Metrics/RunChartData";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	february,
	january,
	leafUnit,
	surroundings,
	upperUnit,
} from "../../../../tests/flowMetricsHarness";
import { deferred } from "../../../../tests/HeldMetricsService";
import type { DayRange } from "../../reads/metricRead";
import type { ChartUnit } from "../chartUnit";
import { useThroughputChart } from "./useThroughputChart";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);
let licenseStatus: { readonly canUsePremiumFeatures: boolean } | null;
vi.mock("../../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({ licenseStatus }),
}));

type Chosen = {
	readonly unit?: ChartUnit;
	readonly range?: DayRange;
	readonly filtered?: boolean;
};
type Call = {
	readonly view: "all" | "filtered";
	readonly month: number;
	readonly answer: ReturnType<typeof deferred<RunChartData>>;
};

const totalling = (total: number) =>
	new RunChartData({ 0: [], 1: [] }, 2, total);

let calls: Call[];
let queryClient: QueryClient;

const callsFor = (view: Call["view"]) =>
	calls.filter((call) => call.view === view);
const answer = (call: Call | undefined, total: number) =>
	actAndSettle(() => call?.answer.resolve(totalling(total)));
const march: DayRange = { from: "2026-03-01", to: "2026-03-10" };
const april: DayRange = { from: "2026-04-01", to: "2026-04-10" };

const cannotBeLoaded = (call: Call | undefined) =>
	actAndSettle(() => call?.answer.reject(new Error("the server is gone")));
const theFilteredSeriesAnswers = (month: number, total: number) =>
	answer(
		callsFor("filtered").findLast((call) => call.month === month),
		total,
	);

const openTheChart = () => {
	const { result, rerender } = renderHook(
		({ unit = leafUnit, range = january, filtered = false }: Chosen) =>
			useThroughputChart(unit, range, { filtered, onFilteredChange: vi.fn() }),
		{ initialProps: {}, wrapper: surroundings(queryClient) },
	);
	return { chart: result, choose: (chosen: Chosen) => rerender(chosen) };
};
type OpenChart = ReturnType<typeof openTheChart>["chart"];

const openTheAnsweredChart = async () => {
	const opened = openTheChart();
	await answer(calls[0], 30);
	return opened;
};

const totalOf = ({ current }: OpenChart) =>
	(current.body as ReactElement<{ data: RunChartData }>).props.data.total;

beforeEach(() => {
	// Tells the hook about an answer in the same tick, so that each step sees it.
	notifyManager.setScheduler(queueMicrotask);
	queryClient = new QueryClient();
	licenseStatus = { canUsePremiumFeatures: true };
	calls = [];
	flowMetricsComeFrom({
		getThroughput: (_unit: number, start: Date, _end: Date, view = "all") => {
			const call = {
				view: view as Call["view"],
				month: start.getMonth() + 1,
				answer: deferred<RunChartData>(),
			};
			calls.push(call);
			return call.answer.promise;
		},
	});
});

describe("The throughput chart", () => {
	it("has nothing to draw or dim until its first answer arrives", async () => {
		const { chart } = openTheChart();

		expect(chart.current).toMatchObject({
			status: "loading",
			hasContentToDim: false,
			body: null,
		});

		await answer(calls[0], 30);
		expect(chart.current).toMatchObject({
			status: "ready",
			hasContentToDim: true,
		});
		expect(totalOf(chart)).toBe(30);
	});

	it.each([
		["green", 1, []],
		["red", 0, []],
		["green", 0, [0, 1, 2, 3, 4]],
	])(
		"is rated %s with %i items closed every day and the blackout days %j",
		async (rating, perDay, blackoutDays) => {
			const { chart } = openTheChart();
			const days = [0, 1, 2, 3, 4].map((day) => [
				day,
				Array.from({ length: perDay }, () => ({ id: day }) as never),
			]);

			await actAndSettle(() =>
				calls[0].answer.resolve(
					new RunChartData(
						Object.fromEntries(days),
						5,
						5 * perDay,
						blackoutDays,
					),
				),
			);

			expect(chart.current.header?.ragStatus).toBe(rating);
		},
	);

	it("lists what was closed", async () => {
		const { chart } = openTheChart();
		const item = { id: 1, name: "Pay by card" };
		await actAndSettle(() =>
			calls[0].answer.resolve(
				new RunChartData(
					{ 0: [item as never], 1: [], 2: [], 3: [], 4: [] },
					5,
					1,
				),
			),
		);

		expect(chart.current.viewData).toMatchObject({
			title: "Stories Completed",
			context: "closedItems",
			ownerKind: "team",
			items: [{ name: "Pay by card" }],
		});
	});
});

describe("The list behind the filtered throughput chart", () => {
	it("holds what the filtered chart draws, not everything that was closed", async () => {
		const closed = (...ids: number[]) =>
			new RunChartData(
				{ 0: ids.map((id) => ({ id }) as never) },
				1,
				ids.length,
			);
		const { chart, choose } = openTheChart();
		await actAndSettle(() => calls[0].answer.resolve(closed(1, 2)));

		choose({ filtered: true });
		await actAndSettle(() => callsFor("filtered")[0].answer.resolve(closed(2)));

		expect(chart.current.viewData?.items.map(({ id }) => id)).toEqual([2]);
	});
});

describe("The throughput chart after the reader picked another range", () => {
	it("dims the latest chart it had until the new answer arrives", async () => {
		const { chart, choose } = await openTheAnsweredChart();

		choose({ range: february });

		expect(chart.current).toMatchObject({
			status: "loading",
			hasContentToDim: true,
		});
		expect(totalOf(chart)).toBe(30);
		await answer(calls[1], 90);
		expect(chart.current.status).toBe("ready");
		expect(totalOf(chart)).toBe(90);

		choose({ range: march });
		expect(chart.current.status).toBe("loading");
		expect(totalOf(chart)).toBe(90);
	});

	it.each([
		["last", [2, 3, 4], ["loading 30", "loading 30", "ready 4"]],
		["in between", [2, 4, 3], ["loading 30", "ready 4", "ready 4"]],
		["first", [4, 2, 3], ["ready 4", "ready 4", "ready 4"]],
	])(
		"settles on the last range picked when its answer arrives %s",
		async (_when, arrivals, expected) => {
			const { chart, choose } = await openTheAnsweredChart();
			for (const range of [february, march, april]) choose({ range });
			expect(calls.map((call) => call.month)).toEqual([1, 2, 3, 4]);
			const [first, second, third] = arrivals.map((month) => () => {
				const call = calls.find((asked) => asked.month === month);
				return answer(call, month);
			});
			const reads = () => `${chart.current.status} ${totalOf(chart)}`;

			await first();
			expect(reads()).toBe(expected[0]);
			await second();
			expect(reads()).toBe(expected[1]);
			await third();
			expect(reads()).toBe(expected[2]);
		},
	);
});

describe("The throughput chart when its data cannot be loaded", () => {
	beforeEach(() => {
		vi.spyOn(console, "error").mockImplementation(() => {});
	});
	afterEach(() => {
		vi.restoreAllMocks();
	});

	it("has nothing to draw when there never was an answer", async () => {
		const { chart } = openTheChart();

		await cannotBeLoaded(calls[0]);

		expect(chart.current).toMatchObject({
			status: "error",
			hasContentToDim: false,
			body: null,
		});
	});

	it("keeps the chart it had, and comes back with the next range that loads", async () => {
		const { chart, choose } = await openTheAnsweredChart();
		choose({ range: february });

		await cannotBeLoaded(calls[1]);
		expect(chart.current.status).toBe("error");
		expect(totalOf(chart)).toBe(30);

		choose({ range: march });
		expect(chart.current.status).toBe("loading");
		await answer(calls[2], 7);
		expect(chart.current.status).toBe("ready");
		expect(totalOf(chart)).toBe(7);
	});

	it("says nothing about a range the reader has left", async () => {
		const { chart, choose } = await openTheAnsweredChart();
		choose({ range: february });
		choose({ range: march });

		await cannotBeLoaded(calls[1]);

		expect(chart.current.status).toBe("loading");
	});

	it("never keeps the chart of another unit", async () => {
		const { chart, choose } = await openTheAnsweredChart();
		choose({ unit: { ...leafUnit, number: 8 } });

		await cannotBeLoaded(calls[1]);

		expect(chart.current).toMatchObject({ status: "error", body: null });
	});
});

describe("The filtered view of the throughput chart", () => {
	it("is not offered until the licence is known", async () => {
		licenseStatus = null;

		const { chart } = await openTheAnsweredChart();

		const { filterToggle } = (
			chart.current.body as ReactElement<{
				filterToggle: ReactElement<{ isPremium: boolean }>;
			}>
		).props;
		expect(filterToggle.props.isPremium).toBe(false);
	});

	it("is asked only once the reader wants it, and once", async () => {
		const { chart, choose } = await openTheAnsweredChart();
		expect(callsFor("filtered")).toHaveLength(0);

		choose({ filtered: true });
		await theFilteredSeriesAnswers(1, 3);
		choose({ filtered: false });
		expect(totalOf(chart)).toBe(30);
		choose({ filtered: true });

		expect(totalOf(chart)).toBe(3);
		expect(callsFor("filtered")).toHaveLength(1);
	});

	it("keeps the unfiltered chart to dim until it arrives", async () => {
		const { chart, choose } = await openTheAnsweredChart();

		choose({ filtered: true });

		expect(chart.current).toMatchObject({
			status: "loading",
			hasContentToDim: true,
		});
		expect(totalOf(chart)).toBe(30);
		await theFilteredSeriesAnswers(1, 3);
		expect(chart.current.status).toBe("ready");
		expect(totalOf(chart)).toBe(3);
	});

	it("follows the range, and never shows the range the reader has left", async () => {
		const { chart, choose } = await openTheAnsweredChart();
		choose({ filtered: true });

		choose({ filtered: true, range: february });
		await answer(callsFor("all")[1], 90);
		expect(chart.current.status).toBe("loading");
		await theFilteredSeriesAnswers(2, 9);
		await theFilteredSeriesAnswers(1, 3);

		expect(chart.current.status).toBe("ready");
		expect(totalOf(chart)).toBe(9);
	});

	it("shows the unfiltered chart of the new range rather than the filtered one of the old", async () => {
		const { chart, choose } = await openTheAnsweredChart();
		choose({ filtered: true });
		await theFilteredSeriesAnswers(1, 3);

		choose({ filtered: true, range: february });
		await answer(callsFor("all")[1], 90);

		expect(chart.current.status).toBe("loading");
		expect(totalOf(chart)).toBe(90);
	});

	it.each([
		["the unit was updated", { ...leafUnit, updatedAt: 2 }],
		["another level has a unit of the same number", upperUnit],
	])("is asked again when %s", async (_why, unit) => {
		const { choose } = await openTheAnsweredChart();
		choose({ filtered: true });
		await theFilteredSeriesAnswers(1, 3);

		choose({ filtered: true, unit });

		expect(callsFor("filtered")).toHaveLength(2);
	});

	it("says when it cannot be loaded, until the reader turns it off", async () => {
		const logged = vi.spyOn(console, "error").mockImplementation(() => {});
		const { chart, choose } = await openTheAnsweredChart();
		const failure = new Error("the server is gone");
		choose({ filtered: true });

		await actAndSettle(() => callsFor("filtered")[0].answer.reject(failure));

		expect(chart.current.status).toBe("error");
		expect(logged).toHaveBeenCalledExactlyOnceWith(
			"Error fetching filtered throughput:",
			failure,
		);
		choose({ filtered: false });
		expect(chart.current.status).toBe("ready");
		choose({ filtered: true });
		expect(chart.current.status).toBe("error");
		expect(callsFor("filtered")).toHaveLength(1);
		logged.mockRestore();
	});

	it("is asked for the next range after it failed for this one", async () => {
		const logged = vi.spyOn(console, "error").mockImplementation(() => {});
		const { chart, choose } = await openTheAnsweredChart();
		choose({ filtered: true });
		await cannotBeLoaded(callsFor("filtered")[0]);

		choose({ filtered: true, range: february });
		await answer(callsFor("all")[1], 90);

		expect(chart.current.status).toBe("loading");
		await theFilteredSeriesAnswers(2, 9);
		expect(chart.current.status).toBe("ready");
		expect(totalOf(chart)).toBe(9);
		logged.mockRestore();
	});
});
