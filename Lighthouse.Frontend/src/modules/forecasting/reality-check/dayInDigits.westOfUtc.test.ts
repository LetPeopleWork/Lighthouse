import { describe, expect, it } from "vitest";
import { dayInDigits } from "./realityCheckCopy";

describe("The day of a period, for a reader west of UTC", () => {
	it("is the day it names, not the evening before", () => {
		expect(new Date(2026, 8, 26).getTimezoneOffset()).toBeGreaterThan(0);

		expect(dayInDigits("2026-09-26", "de-CH")).toBe("26.09.2026");
	});
});
