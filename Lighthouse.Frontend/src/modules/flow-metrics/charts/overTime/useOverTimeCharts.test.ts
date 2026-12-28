import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { PercentilesSelection } from "../../../../models/Metrics/PercentilesOverTimeSnapshot";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	january,
	leafUnit,
	surroundings,
} from "../../../../tests/flowMetricsHarness";
import type { DayRange } from "../../reads/metricRead";
import { usePercentilesOverTimeChart } from "./usePercentilesOverTimeChart";
import { useProcessBehaviourOverTimeChart } from "./useProcessBehaviourOverTimeChart";
import { useWithinSleOverTimeChart } from "./useWithinSleOverTimeChart";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);

const february: DayRange = { from: "2026-02-01", to: "2026-02-28" };

const onItsWay = () => new Promise<never>(() => {});

const recorded = [{ recordedAt: "2026-01-02", p50: 1, p70: 2, p85: 3, p95: 4 }];

type Asking = {
	readonly selection: PercentilesSelection;
	readonly range: DayRange;
};

const openPercentiles = async () => {
	const rendered = renderHook(
		({ selection, range }: Asking) =>
			usePercentilesOverTimeChart(leafUnit, range, {
				selection,
				onSelectionChange: () => {},
			}),
		{
			wrapper: surroundings(),
			initialProps: { selection: 30, range: january } as Asking,
		},
	);
	await actAndSettle(() => {});
	const choose = (asking: Asking) =>
		actAndSettle(() => rendered.rerender(asking));
	return { result: rendered.result, choose };
};

const seriesOf = (view: { body: unknown }) =>
	(view.body as { props: { series: unknown } }).props.series;

beforeEach(() => {
	// Tells the hook about an answer in the same tick, so that each step sees it.
	notifyManager.setScheduler(queueMicrotask);
});

describe("The charts over time", () => {
	it("tell a record that is on its way apart from one that holds nothing", async () => {
		flowMetricsComeFrom({ getPercentilesOverTime: onItsWay });
		const waiting = await openPercentiles();

		expect(waiting.result.current.status).toBe("loading");
		expect(waiting.result.current.hasContentToDim).toBe(false);
		expect(seriesOf(waiting.result.current)).toBeNull();

		flowMetricsComeFrom({ getPercentilesOverTime: async () => [] });
		const empty = await openPercentiles();

		expect(empty.result.current.status).toBe("ready");
		expect(seriesOf(empty.result.current)).toEqual([]);
	});

	it("never show an earlier choice as ready, and keep an earlier range only as a picture to dim", async () => {
		const getPercentilesOverTime = vi.fn(async () => recorded);
		flowMetricsComeFrom({ getPercentilesOverTime });
		const chart = await openPercentiles();
		getPercentilesOverTime.mockImplementation(onItsWay);

		await chart.choose({ selection: 60, range: january });
		expect(chart.result.current.status).toBe("loading");
		expect(seriesOf(chart.result.current)).toBeNull();
		expect(chart.result.current.hasContentToDim).toBe(true);

		await chart.choose({ selection: 30, range: january });
		expect(chart.result.current.status).toBe("ready");
		expect(getPercentilesOverTime).toHaveBeenCalledTimes(2);

		await chart.choose({ selection: 30, range: february });
		expect(chart.result.current.status).toBe("loading");
		expect(seriesOf(chart.result.current)).toEqual(recorded);
		expect(chart.result.current.hasContentToDim).toBe(true);
	});

	it("never draw the record of a range the reader has left, however late it arrives", async () => {
		const answers: ((days: typeof recorded) => void)[] = [];
		flowMetricsComeFrom({
			getPercentilesOverTime: () =>
				new Promise((answer) => answers.push(answer)),
		});
		const chart = await openPercentiles();
		await chart.choose({ selection: 30, range: february });
		const ofFebruary = [{ ...recorded[0], recordedAt: "2026-02-02" }];

		await actAndSettle(() => answers[1](ofFebruary));
		await actAndSettle(() => answers[0](recorded));

		expect(seriesOf(chart.result.current)).toEqual(ofFebruary);
		expect(chart.result.current.status).toBe("ready");
	});

	it("say that a record could not be loaded", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		flowMetricsComeFrom({
			getWithinSleOverTime: () => Promise.reject(new Error("offline")),
		});

		const { result } = renderHook(
			() =>
				useWithinSleOverTimeChart(leafUnit, january, {
					horizon: 30,
					onHorizonChange: () => {},
				}),
			{ wrapper: surroundings() },
		);
		await actAndSettle(() => {});

		expect(result.current.status).toBe("error");
	});

	it("hand on the days of the share within the SLE in the words the chart reads", async () => {
		const day = {
			recordedAt: "2026-01-02",
			horizon: 30,
			closedCount: 3,
			withinCount: 2,
			slePercentile: 70,
			sleDays: 10,
		};
		const answered = {
			currentSlePercentile: 70,
			currentSleDays: 10,
			minimumClosed: 5,
			days: [
				{
					...day,
					origin: "FilledIn",
					verdict: "TooFew",
					sharePercent: null,
				},
				{ ...day, origin: "Recorded", verdict: "Measured", sharePercent: 67 },
			],
		};
		flowMetricsComeFrom({ getWithinSleOverTime: async () => answered });

		const { result } = renderHook(
			() =>
				useWithinSleOverTimeChart(leafUnit, january, {
					horizon: 30,
					onHorizonChange: () => {},
				}),
			{ wrapper: surroundings() },
		);
		await actAndSettle(() => {});

		expect(result.current.body).toMatchObject({ props: { answer: answered } });
	});

	it("ask nothing about the limits of the Feature size on a unit of the lowest level", async () => {
		const getProcessBehaviorOverTime = vi.fn(async () => []);
		flowMetricsComeFrom({ getProcessBehaviorOverTime });

		const { result } = renderHook(
			() =>
				useProcessBehaviourOverTimeChart(leafUnit, january, {
					metricType: "FeatureSize",
					onMetricTypeChange: () => {},
				}),
			{ wrapper: surroundings() },
		);
		await actAndSettle(() => {});

		expect(getProcessBehaviorOverTime).not.toHaveBeenCalled();
		expect(result.current.status).toBe("ready");
		expect(seriesOf(result.current)).toEqual([]);
	});
});

/** An answer nobody holds any more is dropped on the next turn of the timers. */
const aTurnLater = async () => {
	await new Promise<void>((turn) => {
		setTimeout(turn, 0);
	});
	await actAndSettle(() => {});
};

describe("The records chosen on a chart over time", () => {
	it("are asked for once each in a range, and only the shown one in the next range", async () => {
		const getPercentilesOverTime = vi.fn(
			async (..._asked: unknown[]) => recorded,
		);
		flowMetricsComeFrom({ getPercentilesOverTime });
		const chart = await openPercentiles();
		const choose = async (selection: PercentilesSelection) => {
			await chart.choose({ selection, range: january });
			await aTurnLater();
		};
		await choose(60);
		await choose(30);
		await choose(60);

		expect(getPercentilesOverTime).toHaveBeenCalledTimes(2);

		await chart.choose({ selection: 60, range: february });
		await aTurnLater();

		expect(getPercentilesOverTime.mock.calls.map((asked) => asked[1])).toEqual([
			30, 60, 60,
		]);
	});
});
