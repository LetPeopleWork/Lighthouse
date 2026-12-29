import { describe, expect, it } from "vitest";
import { rangeLineOf, updatedLineOf } from "./metricsReportLines";

describe("The days a metrics report covers", () => {
	it.each([
		["one day", 1, "2026-10-02", "2026-10-02", "Last day, 2 Oct 2026"],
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
	const known = { updatedAt: new Date(2026, 9, 2, 9, 5).getTime() };

	it.each([
		["left open while it is on its way", null, "loading", "Data updated …"],
		[
			"left open while it is asked again, though one is known",
			known,
			"loading",
			"Data updated …",
		],
		[
			"said not to have loaded, though one is known",
			known,
			"error",
			"Could not load when the data was updated",
		],
	] as const)("is %s", (_, unit, status, line) => {
		expect(updatedLineOf({ unit, status })).toBe(line);
	});

	it.each([0, Number.NaN])(
		"is no moment for a unit that never was (%s)",
		(updatedAt) => {
			expect(updatedLineOf({ unit: { updatedAt }, status: "ready" })).toBe(
				"Data not updated yet",
			);
		},
	);
});
