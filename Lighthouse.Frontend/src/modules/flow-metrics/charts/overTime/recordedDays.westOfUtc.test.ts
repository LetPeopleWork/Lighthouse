import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	january,
	leafUnit,
	surroundings,
} from "../../../../tests/flowMetricsHarness";
import { useProcessBehaviourOverTimeChart } from "./useProcessBehaviourOverTimeChart";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);

beforeEach(() => {
	notifyManager.setScheduler(queueMicrotask);
});

describe("The recorded days of a chart over time, west of UTC", () => {
	it("stay the days they were recorded on", async () => {
		flowMetricsComeFrom({
			getProcessBehaviorOverTime: async () => [
				{ recordedAt: "2026-01-02", unpl: 9, average: 5, lnpl: 1 },
			],
		});

		const { result } = renderHook(
			() =>
				useProcessBehaviourOverTimeChart(leafUnit, january, {
					metricType: "Throughput",
					onMetricTypeChange: () => {},
				}),
			{ wrapper: surroundings() },
		);
		await actAndSettle(() => {});

		expect(result.current.body).toMatchObject({
			props: { series: [{ recordedAt: "2026-01-02" }] },
		});
	});
});
