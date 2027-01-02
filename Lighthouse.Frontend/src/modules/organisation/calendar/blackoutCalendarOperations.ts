import { graphql } from "../../../generated";
import type { DayOfWeek as DayOfWeekAnswer } from "../../../generated/graphql";
import type { IBlackoutPeriod } from "../../../models/BlackoutPeriod";
import type {
	DayOfWeek,
	IRecurringBlackoutRule,
} from "../../../models/RecurringBlackoutRule";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { failWhenRefused } from "../refusedChange";

export type BlackoutPeriodEntry = Omit<IBlackoutPeriod, "id">;

export type RecurringBlackoutRuleEntry = Omit<
	IRecurringBlackoutRule,
	"id" | "summary"
>;

const DAY_ASKED: Record<DayOfWeek, DayOfWeekAnswer> = {
	Monday: "MONDAY",
	Tuesday: "TUESDAY",
	Wednesday: "WEDNESDAY",
	Thursday: "THURSDAY",
	Friday: "FRIDAY",
	Saturday: "SATURDAY",
	Sunday: "SUNDAY",
};

const DAY_ANSWERED: Record<DayOfWeekAnswer, DayOfWeek> = {
	MONDAY: "Monday",
	TUESDAY: "Tuesday",
	WEDNESDAY: "Wednesday",
	THURSDAY: "Thursday",
	FRIDAY: "Friday",
	SATURDAY: "Saturday",
	SUNDAY: "Sunday",
};

const blackoutPeriodsQuery = graphql(`
	query BlackoutPeriods {
		blackoutPeriods {
			id
			start
			end
			description
		}
	}
`);

const blackoutDaysQuery = graphql(`
	query BlackoutDays($from: LocalDate!, $to: LocalDate!) {
		blackoutDays(from: $from, to: $to)
	}
`);

const createPeriodMutation = graphql(`
	mutation CreateBlackoutPeriod($start: LocalDate!, $end: LocalDate!, $description: String!) {
		createBlackoutPeriod(start: $start, end: $end, description: $description) {
			refusal {
				reason
				message
			}
		}
	}
`);

const editPeriodMutation = graphql(`
	mutation EditBlackoutPeriod($id: Int!, $start: LocalDate!, $end: LocalDate!, $description: String!) {
		editBlackoutPeriod(id: $id, start: $start, end: $end, description: $description) {
			refusal {
				reason
				message
			}
		}
	}
`);

const deletePeriodMutation = graphql(`
	mutation DeleteBlackoutPeriod($id: Int!) {
		deleteBlackoutPeriod(id: $id) {
			refusal {
				reason
				message
			}
		}
	}
`);

const recurringRulesQuery = graphql(`
	query RecurringBlackoutRules {
		recurringBlackoutRules {
			id
			weekdays
			intervalWeeks
			start
			end
			description
			summary
		}
	}
`);

const createRuleMutation = graphql(`
	mutation CreateRecurringBlackoutRule($weekdays: [DayOfWeek!]!, $intervalWeeks: Int!, $start: LocalDate!, $end: LocalDate, $description: String!) {
		createRecurringBlackoutRule(weekdays: $weekdays, intervalWeeks: $intervalWeeks, start: $start, end: $end, description: $description) {
			refusal {
				reason
				message
			}
		}
	}
`);

const editRuleMutation = graphql(`
	mutation EditRecurringBlackoutRule($id: Int!, $weekdays: [DayOfWeek!]!, $intervalWeeks: Int!, $start: LocalDate!, $end: LocalDate, $description: String!) {
		editRecurringBlackoutRule(id: $id, weekdays: $weekdays, intervalWeeks: $intervalWeeks, start: $start, end: $end, description: $description) {
			refusal {
				reason
				message
			}
		}
	}
`);

const deleteRuleMutation = graphql(`
	mutation DeleteRecurringBlackoutRule($id: Int!) {
		deleteRecurringBlackoutRule(id: $id) {
			refusal {
				reason
				message
			}
		}
	}
`);

export const readBlackoutPeriods = async (): Promise<IBlackoutPeriod[]> => [
	...(await askGraphQl(blackoutPeriodsQuery, {})).blackoutPeriods,
];

export const readBlackoutDays = async (
	from: string,
	to: string,
): Promise<string[]> => [
	...(await askGraphQl(blackoutDaysQuery, { from, to })).blackoutDays,
];

export const createBlackoutPeriod = async ({
	start,
	end,
	description,
}: BlackoutPeriodEntry): Promise<void> => {
	const answer = await askGraphQl(createPeriodMutation, {
		start,
		end,
		description,
	});
	failWhenRefused(answer.createBlackoutPeriod.refusal);
};

export const updateBlackoutPeriod = async (
	id: number,
	{ start, end, description }: BlackoutPeriodEntry,
): Promise<void> => {
	const answer = await askGraphQl(editPeriodMutation, {
		id,
		start,
		end,
		description,
	});
	failWhenRefused(answer.editBlackoutPeriod.refusal);
};

export const deleteBlackoutPeriod = async (id: number): Promise<void> => {
	const answer = await askGraphQl(deletePeriodMutation, { id });
	failWhenRefused(answer.deleteBlackoutPeriod.refusal);
};

export const readRecurringBlackoutRules = async (): Promise<
	IRecurringBlackoutRule[]
> =>
	(await askGraphQl(recurringRulesQuery, {})).recurringBlackoutRules.map(
		(rule) => ({
			...rule,
			weekdays: rule.weekdays.map((day) => DAY_ANSWERED[day]),
			end: rule.end ?? null,
		}),
	);

const askedRule = ({
	weekdays,
	intervalWeeks,
	start,
	end,
	description,
}: RecurringBlackoutRuleEntry) => ({
	weekdays: weekdays.map((day) => DAY_ASKED[day]),
	intervalWeeks,
	start,
	end,
	description,
});

export const createRecurringBlackoutRule = async (
	rule: RecurringBlackoutRuleEntry,
): Promise<void> => {
	const answer = await askGraphQl(createRuleMutation, askedRule(rule));
	failWhenRefused(answer.createRecurringBlackoutRule.refusal);
};

export const updateRecurringBlackoutRule = async (
	id: number,
	rule: RecurringBlackoutRuleEntry,
): Promise<void> => {
	const answer = await askGraphQl(editRuleMutation, {
		id,
		...askedRule(rule),
	});
	failWhenRefused(answer.editRecurringBlackoutRule.refusal);
};

export const deleteRecurringBlackoutRule = async (
	id: number,
): Promise<void> => {
	const answer = await askGraphQl(deleteRuleMutation, { id });
	failWhenRefused(answer.deleteRecurringBlackoutRule.refusal);
};
