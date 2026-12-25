import type { IWorkItem } from "../../models/WorkItem";
import { calculateHistoricalAge, daysBothEndsCounted } from "./age";

// Started shortly before midnight UTC on the 9th, which an instance ahead of UTC already calls the 10th.
const startedAtNight = {
	startedDate: new Date("2026-06-09T23:00:00Z"),
	startedDay: "2026-06-10",
} as IWorkItem;

describe("calculateHistoricalAge", () => {
	it("gives the age the server gives, counted from the instance's day the item started on", () => {
		expect(
			calculateHistoricalAge(startedAtNight, new Date(2026, 5, 12, 12)),
		).toBe(3);
	});

	it("is at least one day, for a day before the item started", () => {
		expect(
			calculateHistoricalAge(startedAtNight, new Date(2026, 5, 1, 12)),
		).toBe(1);
	});
});

describe("daysBothEndsCounted", () => {
	it.each([
		["2026-06-10", "2026-06-10", 1],
		["2026-06-10", "2026-06-11", 2],
		["2026-03-01", "2026-04-01", 32],
		["2025-12-31", "2026-01-01", 2],
	])("counts %s to %s as %i", (first, last, days) => {
		expect(daysBothEndsCounted(first, last)).toBe(days);
	});
});
