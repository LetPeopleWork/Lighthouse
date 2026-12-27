import { describe, expect, it } from "vitest";
import { metricTotalOf } from "./metricTotal";

const answered = {
	total: 3,
	dailyAverage: 0.3,
	comparison: {
		direction: "DOWN",
		metricLabel: "Total Throughput",
		currentLabel: "21 Sep to 30 Sep",
		currentValue: "3",
		previousLabel: "11 Sep to 20 Sep",
		previousValue: "6",
		percentageDelta: "-50.0%",
		detailRows: [{ label: "85%", currentValue: "3", previousValue: "6" }],
	},
} as const;

describe("A total and what it is compared with", () => {
	it("carries every word the trend shows", () => {
		expect(
			metricTotalOf({
				...answered,
				comparison: {
					...answered.comparison,
					detailRows: [...answered.comparison.detailRows],
				},
			}),
		).toEqual({
			total: 3,
			dailyAverage: 0.3,
			comparison: {
				direction: "down",
				metricLabel: "Total Throughput",
				currentLabel: "21 Sep to 30 Sep",
				currentValue: "3",
				previousLabel: "11 Sep to 20 Sep",
				previousValue: "6",
				percentageDelta: "-50.0%",
				detailRows: [{ label: "85%", currentValue: "3", previousValue: "6" }],
			},
		});
	});

	it.each([
		["FLAT", "flat"],
		["NONE", "none"],
	] as const)("reads the direction %s as %s", (direction, read) => {
		const { comparison } = metricTotalOf({
			...answered,
			comparison: { ...answered.comparison, direction, detailRows: null },
		});

		expect(comparison.direction).toBe(read);
	});
});
