import type { TrendPayload } from "../../pages/Common/MetricsView/trendTypes";

export interface IInfoWidgetComparison extends TrendPayload {}

export interface IPercentileValueDto {
	percentile: number;
	value: number;
}

export interface IFeatureSizePercentilesInfo {
	percentiles: IPercentileValueDto[];
	comparison: IInfoWidgetComparison;
}
