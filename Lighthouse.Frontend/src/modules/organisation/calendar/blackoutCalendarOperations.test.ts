import { expect, it, vi } from "vitest";
import type { DayOfWeek } from "../../../models/RecurringBlackoutRule";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import {
	createRecurringBlackoutRule,
	readRecurringBlackoutRules,
} from "./blackoutCalendarOperations";

vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl: vi.fn() }));

const theWeek: DayOfWeek[] = [
	"Monday",
	"Tuesday",
	"Wednesday",
	"Thursday",
	"Friday",
	"Saturday",
	"Sunday",
];

const theWeekOnTheServer = [
	"MONDAY",
	"TUESDAY",
	"WEDNESDAY",
	"THURSDAY",
	"FRIDAY",
	"SATURDAY",
	"SUNDAY",
];

const shutdown = {
	intervalWeeks: 2,
	start: "2026-10-05",
	end: "2026-11-27",
	description: "Shutdown",
};

it("reads a rule with every weekday it repeats on and the day it ends", async () => {
	const answered = { ...shutdown, id: 4, summary: "Every day" };
	vi.mocked(askGraphQl).mockResolvedValue({
		recurringBlackoutRules: [{ ...answered, weekdays: theWeekOnTheServer }],
	});

	expect(await readRecurringBlackoutRules()).toEqual([
		{ ...answered, weekdays: theWeek },
	]);
});

it("sends every weekday a new rule repeats on", async () => {
	vi.mocked(askGraphQl).mockResolvedValue({
		createRecurringBlackoutRule: { refusal: null },
	});

	await createRecurringBlackoutRule({ ...shutdown, weekdays: theWeek });

	expect(askGraphQl).toHaveBeenLastCalledWith(expect.anything(), {
		...shutdown,
		weekdays: theWeekOnTheServer,
	});
});
