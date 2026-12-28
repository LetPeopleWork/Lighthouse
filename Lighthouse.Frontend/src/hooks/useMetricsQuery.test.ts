import { describe, expect, it } from "vitest";
import { dayOf } from "./useMetricsQuery";

describe("dayOf", () => {
	it("reads a calendar day as that day in the viewer's own zone", () => {
		const day = dayOf("2026-03-09");

		expect(day.getFullYear()).toBe(2026);
		expect(day.getMonth()).toBe(2);
		expect(day.getDate()).toBe(9);
	});

	it("refuses something that is not a calendar day and names it", () => {
		expect(() => dayOf("2026-02-30")).toThrow(
			new TypeError("2026-02-30 is not a calendar day."),
		);
	});
});
