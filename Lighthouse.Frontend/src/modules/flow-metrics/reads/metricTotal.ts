import { graphql } from "../../../generated";
import type {
	TrendDirection as AnsweredDirection,
	MetricComparisonFieldsFragment,
	MetricTotalFieldsFragment,
} from "../../../generated/graphql";
import type {
	TrendDirection,
	TrendPayload,
} from "../../../pages/Common/MetricsView/trendTypes";

graphql(`
	fragment MetricTotalFields on MetricTotal {
		total
		dailyAverage
		comparison {
			...MetricComparisonFields
		}
	}
`);

graphql(`
	fragment MetricComparisonFields on MetricComparison {
			direction
			metricLabel
			currentLabel
			currentValue
			previousLabel
			previousValue
			percentageDelta
			detailRows {
				label
				currentValue
				previousValue
			}
	}
`);

export type MetricTotal = {
	readonly total: number;
	readonly dailyAverage: number;
	readonly comparison: TrendPayload;
};

const directions: Record<AnsweredDirection, TrendDirection> = {
	NONE: "none",
	UP: "up",
	DOWN: "down",
	FLAT: "flat",
};

export const trendOf = (
	comparison: MetricComparisonFieldsFragment,
): TrendPayload => ({
	direction: directions[comparison.direction],
	metricLabel: comparison.metricLabel,
	currentLabel: comparison.currentLabel ?? undefined,
	currentValue: comparison.currentValue ?? undefined,
	previousLabel: comparison.previousLabel ?? undefined,
	previousValue: comparison.previousValue ?? undefined,
	percentageDelta: comparison.percentageDelta ?? undefined,
	detailRows: comparison.detailRows ?? undefined,
});

export const metricTotalOf = ({
	total,
	dailyAverage,
	comparison,
}: MetricTotalFieldsFragment): MetricTotal => ({
	total,
	dailyAverage,
	comparison: trendOf(comparison),
});
