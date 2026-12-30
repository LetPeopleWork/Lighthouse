import { graphql } from "../../../generated";
import type { EstimationStatus as AnsweredStatus } from "../../../generated/graphql";
import type {
	EstimationVsCycleTimeStatus,
	IEstimationVsCycleTimeResponse,
} from "../../../models/Metrics/EstimationVsCycleTimeData";
import type { IFeatureSizeEstimationResponse } from "../../../models/Metrics/FeatureSizeEstimationData";
import type { IWorkItem } from "../../../models/WorkItem";
import { forecastedItemOf } from "./flowItemFields";
import { metricRead } from "./metricRead";

const statuses: Record<AnsweredStatus, EstimationVsCycleTimeStatus> = {
	NOT_CONFIGURED: "NotConfigured",
	NO_DATA: "NoData",
	READY: "Ready",
};

/** The estimates of the Features in the size chart, which only a unit above the lowest level has. */
export const sizeAgainstEstimateRead = metricRead({
	name: "sizeAgainstEstimate",
	document: graphql(`
		query SizeAgainstEstimate(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					sizeAgainstEstimate {
						status
						estimationUnit
						useNonNumericEstimation
						categoryValues
						featureEstimations {
							featureId
							estimationNumericValue
							estimationDisplayValue
						}
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ sizeAgainstEstimate }): IFeatureSizeEstimationResponse => {
		if (!sizeAgainstEstimate) throw new Error("There are no estimates here.");
		const { status, categoryValues, featureEstimations, ...rest } =
			sizeAgainstEstimate;
		return {
			...rest,
			status: statuses[status],
			categoryValues: [...categoryValues],
			featureEstimations: [...featureEstimations],
		};
	},
	failureMessage: "Error fetching feature size estimation data:",
});

export type EstimateAgainstCycleTime = IEstimationVsCycleTimeResponse & {
	/** The closed items the points name. */
	readonly items: IWorkItem[];
};

export const estimateAgainstCycleTimeRead = metricRead({
	name: "estimateAgainstCycleTime",
	document: graphql(`
		query EstimateAgainstCycleTime(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					estimateAgainstCycleTime {
						status
						diagnostics {
							totalCount
							mappedCount
							unmappedCount
							invalidCount
						}
						estimationUnit
						useNonNumericEstimation
						categoryValues
						dataPoints {
							workItemIds
							estimationNumericValue
							estimationDisplayValue
							cycleTime
						}
						items {
							...FlowItemForecastedFields
							...FlowItemListedFields
						}
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ estimateAgainstCycleTime }): EstimateAgainstCycleTime => {
		const { status, categoryValues, dataPoints, items, ...rest } =
			estimateAgainstCycleTime;
		return {
			...rest,
			status: statuses[status],
			categoryValues: [...categoryValues],
			dataPoints: dataPoints.map((point) => ({
				...point,
				workItemIds: [...point.workItemIds],
			})),
			items: items.map(forecastedItemOf),
		};
	},
	failureMessage: "Error fetching estimation vs cycle time data:",
});
