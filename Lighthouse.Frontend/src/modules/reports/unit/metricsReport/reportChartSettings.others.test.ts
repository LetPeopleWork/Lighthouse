import { describe, expect, it } from "vitest";
import {
	chartSettingsOf,
	type StoredChartSettings,
	storedSettingsOf,
} from "./reportChartSettings";

describe("The settings of the charts that only had a switch of their own", () => {
	it.each([
		{ filtered: true },
		{ filtered: false },
		{ wipLimitLine: false },
		{ trendLine: false },
		{ percentilesOf: "work-item-age" },
		{ percentilesOf: "cycle-time-90" },
		{ horizonDays: 60 },
		{ metric: "feature-size" },
		{ metric: "work-in-progress" },
	])("come back from a chart as they were stored: %j", (stored) => {
		expect(
			storedSettingsOf(chartSettingsOf(stored as StoredChartSettings)),
		).toEqual(stored);
	});
});
