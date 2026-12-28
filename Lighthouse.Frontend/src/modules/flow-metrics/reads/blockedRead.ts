import { graphql } from "../../../generated";
import type { BlockedCountSnapshot } from "../../../models/BlockedCountSnapshot";
import type { IWorkItem } from "../../../models/WorkItem";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { formatLocalDate, parseLocalDate } from "../../../utils/date/localDate";
import { itemOf } from "./flowItemFields";
import { dayRead, readOf } from "./metricRead";

/** The trend compares with the day before the range, so the counts start there. */
export const dayBefore = (day: string): string => {
	const date = parseLocalDate(day) as Date;
	date.setDate(date.getDate() - 1);
	return formatLocalDate(date);
};

const countsDocument = graphql(`
		query BlockedCounts($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					blockedCounts {
					recordedAt
					blockedCount
				}
				}
			}
		}
	`);

export const blockedCountsRead = readOf({
	name: "blockedCounts",
	askedOf: ({ from, to }) => ({ from: dayBefore(from), to }),
	answer: async (
		unitKey,
		asked,
	): Promise<BlockedCountSnapshot[] | undefined> => {
		const { unit } = await askGraphQl(countsDocument, { ...unitKey, ...asked });
		return unit ? [...unit.flowMetrics.blockedCounts] : undefined;
	},
	failureMessage: "Error fetching blocked count history:",
});

export const blockedItemsRead = dayRead({
	name: "blockedItems",
	document: graphql(`
		query BlockedItems($level: Int!, $number: Int!, $day: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetricsOn(day: $day) {
					blockedItems {
					...FlowItemFields
					blockedSince
				}
				}
			}
		}
	`),
	answerOf: ({ blockedItems }): IWorkItem[] =>
		blockedItems.map(({ blockedSince, ...item }) => ({
			// A list offers "Blocked since" only for Work Items, so this one takes every row for one.
			...itemOf({ ...item, isFeature: false }),
			blockedSince: blockedSince ?? undefined,
		})),
	failureMessage: "Error fetching blocked items:",
});
