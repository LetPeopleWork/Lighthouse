import type { IWorkItem } from "../../../models/WorkItem";
import { daysInStateOf } from "./TimeInStateBadge";

const asked = new Date(2026, 5, 12, 12);

describe("daysInStateOf", () => {
	it("counts from the instance's day the state was entered on", () => {
		const item = {
			currentStateEnteredAt: new Date("2026-06-09T23:00:00Z"),
			currentStateEnteredDay: "2026-06-10",
		} as IWorkItem;

		expect(daysInStateOf(item, asked)).toBe(3);
	});

	it("counts no days without a day of entry", () => {
		expect(
			daysInStateOf({ currentStateEnteredDay: null } as IWorkItem, asked),
		).toBe(0);
	});
});
