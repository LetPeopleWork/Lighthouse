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
} from "../../../../tests/flowMetricsHarness";
import { useTotalAgeOverTimeChart } from "../workInProgress/useTotalAgeOverTimeChart";
import { useLoadBalanceChart } from "./useLoadBalanceChart";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);

// The total age went from 10 to 50, and both charts have a baseline with an average of 2.
const behaviour = async () => ({
	status: "READY",
	statusReason: "",
	xAxisKind: "DATE",
	average: 2,
	upperNaturalProcessLimit: 5,
	lowerNaturalProcessLimit: 0,
	baselineConfigured: true,
	points: [10, 50].map((yValue, index) => ({
		xValue: `2026-01-0${index + 1}`,
		yValue,
		specialCauses: [],
		itemIds: [],
		isBlackout: false,
	})),
});

const open = async <T>(chart: () => T) => {
	const { result } = renderHook(chart, { wrapper: surroundings() });
	await actAndSettle(() => {});
	return result;
};

const answering = (getProcessBehaviour: () => Promise<unknown>) =>
	flowMetricsComeFrom({
		getProcessBehaviour,
		getInProgressItems: async () => [],
		getTotalWorkItemAge: async () => 8,
		getWorkInProgressOverTime: async () => new RunChartData({ 0: [] }, 1, 0),
	});

beforeEach(() => {
	// Tells the hook about an answer in the same tick, so that each step sees it.
	notifyManager.setScheduler(queueMicrotask);
});

describe("The charts that rate themselves by a process behaviour answer", () => {
	it("weighs load balance against the averages, on the last day of the range", async () => {
		answering(behaviour);

		const result = await open(() => useLoadBalanceChart(leafUnit, january));

		expect(result.current.status).toBe("ready");
		expect(result.current.header?.tipText).toContain("8 > 2");
		expect(result.current.body).toMatchObject({
			props: { data: { baselineAvailable: true } },
		});
	});

	it("rates the total age over time by where the range began and ended", async () => {
		answering(behaviour);

		const result = await open(() =>
			useTotalAgeOverTimeChart(leafUnit, january),
		);

		expect(result.current.header?.ragStatus).toBe("red");
		expect(result.current.header?.tipText).toContain("10 → 50");
	});

	it.each([
		["load balance", useLoadBalanceChart],
		["total age over time", useTotalAgeOverTimeChart],
	] as const)(
		"%s says it could not be loaded when that answer alone fails",
		async (_name, useChart) => {
			answering(() => Promise.reject(new Error("down")));

			const result = await open(() => useChart(leafUnit, january));

			expect(result.current.status).toBe("error");
		},
	);
});
