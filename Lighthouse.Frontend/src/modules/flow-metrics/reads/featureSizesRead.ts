import { graphql } from "../../../generated";
import type { IFeature } from "../../../models/Feature";
import type { IPercentileValue } from "../../../models/PercentileValue";
import { forecastedItemOf } from "./flowItemFields";
import { metricRead } from "./metricRead";
import { trendOf } from "./metricTotal";

/** The sizes of the Features of a range, their percentiles and how those compare with the range before. */
export const featureSizesRead = metricRead({
	name: "featureSizes",
	document: graphql(`
		query FeatureSizes(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					featureSizes {
						items {
							...FlowItemForecastedFields
						}
						hiddenCount
						percentiles {
							percentile
							value
						}
						comparison {
							percentiles {
								percentile
								value
							}
							comparison {
								...MetricComparisonFields
							}
						}
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ featureSizes }) => {
		if (!featureSizes) throw new Error("There are no Feature sizes here.");
		const percentiles: IPercentileValue[] = [...featureSizes.percentiles];
		return {
			features: featureSizes.items.map(forecastedItemOf) as IFeature[],
			hiddenCount: featureSizes.hiddenCount,
			percentiles,
			comparison: {
				percentiles: [...featureSizes.comparison.percentiles],
				comparison: trendOf(featureSizes.comparison.comparison),
			},
		};
	},
	failureMessage: "Error fetching Feature size data:",
});
