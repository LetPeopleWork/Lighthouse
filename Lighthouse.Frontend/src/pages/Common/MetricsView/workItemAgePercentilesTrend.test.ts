import { describe, expect, it } from "vitest";
import type { IPercentileValue } from "../../../models/PercentileValue";
import { computeWorkItemAgePercentilesTrend } from "./workItemAgePercentilesTrend";

const pct = (percentile: number, value: number): IPercentileValue =>
	({ percentile, value }) as IPercentileValue;

describe("computeWorkItemAgePercentilesTrend", () => {
	it("headlines the HIGHEST configured percentile, not the first or the median", () => {
		const trend = computeWorkItemAgePercentilesTrend(
			[pct(50, 3), pct(95, 21), pct(85, 12)],
			[pct(50, 2), pct(95, 14), pct(85, 9)],
		);

		expect(trend.metricLabel).toBe("Highest Work Item Age Percentile");
		expect(trend.currentLabel).toBe("95th percentile, selected range");
		expect(trend.previousLabel).toBe("95th percentile, previous range");
		expect(trend.currentValue).toBe("21 days");
		expect(trend.previousValue).toBe("14 days");
	});

	it("points the arrow at the direction the headline percentile moved", () => {
		const worse = computeWorkItemAgePercentilesTrend(
			[pct(85, 20)],
			[pct(85, 10)],
		);
		const better = computeWorkItemAgePercentilesTrend(
			[pct(85, 10)],
			[pct(85, 20)],
		);
		const unchanged = computeWorkItemAgePercentilesTrend(
			[pct(85, 10)],
			[pct(85, 10)],
		);

		expect(worse.direction).toBe("up");
		expect(better.direction).toBe("down");
		expect(unchanged.direction).toBe("flat");
	});

	it("carries the lower percentiles as detail rows so the arrow is never the whole story", () => {
		const trend = computeWorkItemAgePercentilesTrend(
			[pct(50, 3), pct(85, 12), pct(95, 21)],
			[pct(50, 5), pct(85, 9)],
		);

		expect(trend.detailRows).toEqual([
			{
				label: "50th percentile",
				currentValue: "3 days",
				previousValue: "5 days",
			},
			{
				label: "85th percentile",
				currentValue: "12 days",
				previousValue: "9 days",
			},
		]);
	});

	it("omits detail rows entirely when the highest percentile is the only one configured", () => {
		const trend = computeWorkItemAgePercentilesTrend(
			[pct(85, 4)],
			[pct(85, 4)],
		);

		expect(trend.detailRows).toBeUndefined();
	});

	it("counts a percentile missing from the previous window as zero rather than dropping the row", () => {
		const trend = computeWorkItemAgePercentilesTrend(
			[pct(50, 3), pct(95, 21)],
			[pct(95, 14)],
		);

		expect(trend.direction).toBe("up");
		expect(trend.detailRows).toEqual([
			{
				label: "50th percentile",
				currentValue: "3 days",
				previousValue: "0 days",
			},
		]);
	});

	it.each([
		{ empty: "the previous range", current: [pct(85, 6)], previous: [] },
		{ empty: "the selected range", current: [], previous: [pct(85, 6)] },
		{ empty: "either range", current: [], previous: [] },
	])(
		"claims no trend without percentiles in $empty",
		({ current, previous }) => {
			expect(computeWorkItemAgePercentilesTrend(current, previous)).toEqual({
				direction: "none",
				metricLabel: "Highest Work Item Age Percentile",
			});
		},
	);

	it("says '1 day', not '1 days'", () => {
		const trend = computeWorkItemAgePercentilesTrend(
			[pct(50, 1), pct(85, 1)],
			[pct(85, 2)],
		);

		expect(trend.currentValue).toBe("1 day");
		expect(trend.previousValue).toBe("2 days");
		expect(trend.detailRows?.[0].currentValue).toBe("1 day");
	});
});
