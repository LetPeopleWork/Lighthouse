import { describe, expect, it } from "vitest";
import { rangeLineOf, updatedLineOf } from "./metricsReportLines";

describe("The days a metrics report covers", () => {
	it.each([
		["one day", 1, "2026-10-02", "2026-10-02", "Last day, 2 Oct 2026"],
		[
			"days of one month",
			10,
			"2026-09-21",
			"2026-09-30",
			"Last 10 days, 21 Sep to 30 Sep 2026",
		],
		[
			"days of two years",
			90,
			"2026-11-06",
			"2027-02-03",
			"Last 90 days, 6 Nov 2026 to 3 Feb 2027",
		],
	])("are said for %s", (_, daysBack, from, to, line) => {
		expect(rangeLineOf({ daysBack, from, to })).toBe(line);
	});
});

describe("When the data of the unit was updated", () => {
	it("is said with the time of day", () => {
		expect(updatedLineOf(new Date(2026, 9, 2, 9, 5).getTime())).toBe(
			"Data updated 2 Oct 2026, 09:05",
		);
	});

	it.each([0, Number.NaN])(
		"is no moment for a unit that never was (%s)",
		(updatedAt) => {
			expect(updatedLineOf(updatedAt)).toBe("Data not updated yet");
		},
	);
});
