import { graphql } from "../../../generated";
import type { ICumulativeStateTimeResponse } from "../../../models/Metrics/CumulativeStateTime";
import type { ICumulativeStateTimeCandidateRow } from "../../../models/Metrics/CumulativeStateTimeCandidates";
import type { IWorkItem } from "../../../models/WorkItem";
import { itemOf } from "./flowItemFields";
import { metricRead } from "./metricRead";

/** The items and the Cycle Time of the unit's own a reader narrowed the chart to. */
export type TimePerStateChoices = {
	readonly itemIds?: number[];
	readonly definitionId?: number;
};

export const timePerStateRead = (choices: TimePerStateChoices = {}) =>
	metricRead({
		name: "timePerState",
		document: graphql(`
		query TimePerState($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!, $itemIds: [Int!], $definitionId: Int) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					timePerState(itemIds: $itemIds, definitionId: $definitionId) {
						states {
							state
							workflowOrder
							totalDays
							completedContributionDays
							ongoingContributionDays
							itemCount
							completedItemCount
							ongoingItemCount
							meanDays
							medianDays
						}
					}
				}
			}
		}
	`),
		choices,
		answerOf: ({ timePerState }): ICumulativeStateTimeResponse => ({
			states: timePerState.states.map((row) => ({
				...row,
				medianDays: row.medianDays ?? null,
			})),
		}),
		failureMessage: "Error fetching time per state:",
	});

export type ItemInState = { readonly item: IWorkItem; readonly days: number };

export const timeInStateRead = (state: string, itemIds?: number[]) =>
	metricRead({
		name: "timeInState",
		document: graphql(`
		query TimeInState($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!, $state: String!, $itemIds: [Int!]) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					timeInState(state: $state, itemIds: $itemIds) {
						items {
							item {
								...FlowItemFields
							}
							days
						}
					}
				}
			}
		}
	`),
		choices: { state, itemIds },
		answerOf: ({ timeInState }): ItemInState[] =>
			timeInState.items.map(({ item, days }) => ({ item: itemOf(item), days })),
		failureMessage: "Error fetching the items of a state:",
	});

export const timePerStateCandidatesRead = metricRead({
	name: "timePerStateCandidates",
	document: graphql(`
		query TimePerStateCandidates($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					timePerStateCandidates {
					workItemId
					referenceId
					title
					workItemType
				}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({
		timePerStateCandidates,
	}): ICumulativeStateTimeCandidateRow[] => [...timePerStateCandidates],
	failureMessage: "Error fetching the items to choose from:",
});
