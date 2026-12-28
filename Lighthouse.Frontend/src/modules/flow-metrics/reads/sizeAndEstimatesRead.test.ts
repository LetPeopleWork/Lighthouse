import { beforeEach, describe, expect, it, vi } from "vitest";
import {
	estimateAgainstCycleTimeRead,
	sizeAgainstEstimateRead,
} from "./estimationRead";
import { featureSizesRead } from "./featureSizesRead";

const ask = vi.fn();
vi.mock("../../../services/Api/askGraphQl", () => ({
	askGraphQl: (...asked: unknown[]) => ask(...asked),
}));

const unit = { level: 3, number: 12, updatedAt: 0 };
const range = { from: "2026-09-22", to: "2026-09-30" };
const answering = (flowMetrics: object) =>
	ask.mockResolvedValue({ unit: { flowMetrics } });

beforeEach(() => {
	ask.mockReset();
});

describe("The estimates of the size chart as they arrive", () => {
	it.each([
		["NOT_CONFIGURED", "NotConfigured"],
		["NO_DATA", "NoData"],
		["READY", "Ready"],
	])(
		"keep the status %s and the names of the estimates",
		async (sent, kept) => {
			answering({
				sizeAgainstEstimate: {
					status: sent,
					categoryValues: ["S", "M"],
					featureEstimations: [],
				},
			});

			const answer = await sizeAgainstEstimateRead.live(unit, range).queryFn();

			expect(answer).toMatchObject({
				status: kept,
				categoryValues: ["S", "M"],
			});
		},
	);
});

describe("The estimates against Cycle Time as they arrive", () => {
	it("keep the names of the estimates", async () => {
		answering({
			estimateAgainstCycleTime: {
				status: "READY",
				categoryValues: ["S", "M"],
				dataPoints: [],
				items: [],
			},
		});

		const answer = await estimateAgainstCycleTimeRead
			.live(unit, range)
			.queryFn();

		expect(answer).toMatchObject({ categoryValues: ["S", "M"] });
	});
});

describe("The Feature sizes as they arrive", () => {
	it("keep the percentiles of the comparison with the range before", async () => {
		answering({
			featureSizes: {
				items: [],
				hiddenCount: 0,
				percentiles: [],
				comparison: {
					percentiles: [{ percentile: 85, value: 8 }],
					comparison: { direction: "UP", metricLabel: "Size" },
				},
			},
		});

		const answer = await featureSizesRead.live(unit, range).queryFn();

		expect(answer).toMatchObject({
			comparison: { percentiles: [{ percentile: 85, value: 8 }] },
		});
	});
});
