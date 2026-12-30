import { describe, expect, it } from "vitest";
import { chartSettingsOf } from "./reportChartSettings";

describe("The percentile lines a report hands to a chart", () => {
	// A chart may draw every line it is not told to hide, so silence about a line would show it.
	it("says of every line on offer whether it is drawn", () => {
		expect(chartSettingsOf({ percentileLines: [50, 85] })).toEqual({
			percentileLines: { 50: true, 70: false, 85: true, 95: false },
		});
	});
});
