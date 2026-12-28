import { subDays } from "date-fns";
import { graphql } from "../../../generated";
import { dayOf } from "../../../hooks/useMetricsQuery";
import type { IPercentileValue } from "../../../models/PercentileValue";
import { formatLocalDate } from "../../../utils/date/localDate";
import { type DayRange, dayRead } from "./metricRead";

const readOnDay = (dayAsked?: (range: DayRange) => string) =>
	dayRead({
		name: "workItemAgePercentiles",
		document: graphql(`
			query WorkItemAgePercentiles($level: Int!, $number: Int!, $day: LocalDate!) {
				unit(level: $level, number: $number) {
					flowMetricsOn(day: $day) {
						workItemAgePercentiles {
							percentile
							value
						}
					}
				}
			}
		`),
		dayAsked,
		answerOf: ({ workItemAgePercentiles }): IPercentileValue[] => [
			...workItemAgePercentiles,
		],
		failureMessage: "Error fetching work item age percentiles:",
	});

export const workItemAgePercentilesRead = readOnDay();

/** On the day before the range, where the range before it ended. */
export const earlierWorkItemAgePercentilesRead = readOnDay(({ from }) =>
	formatLocalDate(subDays(dayOf(from), 1)),
);
