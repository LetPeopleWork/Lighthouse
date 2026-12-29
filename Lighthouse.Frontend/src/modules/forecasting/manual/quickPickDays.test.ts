import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { formatLocalDate } from "../../../utils/date/localDate";
import { endOfMonth, endOfWeek } from "./quickPickDays";

describe("the days offered at a click", () => {
	beforeEach(() => {
		vi.useFakeTimers();
	});
	afterEach(() => {
		vi.useRealTimers();
	});

	it.each([
		["a Monday", 5, "2026-10-09"],
		["a Friday", 9, "2026-10-09"],
		["a Saturday", 10, "2026-10-16"],
		["a Sunday", 11, "2026-10-16"],
	])(
		"end the week on the Friday that comes next on %s",
		(_day, today, friday) => {
			vi.setSystemTime(new Date(2026, 9, today, 9));

			expect(formatLocalDate(endOfWeek().toDate())).toBe(friday);
		},
	);

	it("end the month on its last day", () => {
		vi.setSystemTime(new Date(2027, 1, 3, 9));

		expect(formatLocalDate(endOfMonth().toDate())).toBe("2027-02-28");
	});
});
