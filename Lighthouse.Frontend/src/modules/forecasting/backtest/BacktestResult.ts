import type { HowManyForecast } from "../../../models/Forecasts/HowManyForecast";

export type BacktestResult = {
	readonly startDate: Date;
	readonly endDate: Date;
	readonly historicalStartDate: Date;
	readonly historicalEndDate: Date;
	readonly percentiles: HowManyForecast[];
	readonly actualThroughput: number;
	readonly filterApplied?: boolean;
	readonly excludedSummary?: string;
};
