import type { IHowManyForecast } from "../../models/Forecasts/HowManyForecast";
import type { IWhenForecast } from "../../models/Forecasts/WhenForecast";

/** What was calculated: when the items will be done, and how many will be done by the target date. */
export type ManualForecastFigures = {
	readonly whenForecasts: IWhenForecast[];
	readonly howManyForecasts: IHowManyForecast[];
	/** Null when there is nothing to read it off. */
	readonly likelihood: number | null;
	readonly filterApplied: boolean;
	readonly excludedSummary?: string;
	readonly hasSufficientData?: boolean;
};

/** The figures together with the number and the day they were asked for. */
export type ManualForecast = ManualForecastFigures & {
	readonly remainingItems: number | null;
	readonly targetDate: Date | null;
};
