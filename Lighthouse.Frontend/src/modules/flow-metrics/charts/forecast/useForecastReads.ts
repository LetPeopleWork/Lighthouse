import { useQuery } from "@tanstack/react-query";
import type { IForecastInputCandidates } from "../../../../models/Forecasts/ForecastInputCandidates";
import type { RunChartData } from "../../../../models/Metrics/RunChartData";
import { forecastInputCandidatesRead } from "../../reads/forecastInputCandidatesRead";
import type { DayRange, UnitAsked } from "../../reads/metricRead";
import {
	filteredThroughputRead,
	throughputRead,
} from "../../reads/throughputRead";

const NO_DAYS: DayRange = { from: "", to: "" };

/** What a forecast of this unit can start from, or nothing until the answer for this very unit is there. */
export function useForecastInputCandidates(
	unit: UnitAsked,
): IForecastInputCandidates | null {
	const { data } = useQuery({
		...forecastInputCandidatesRead.live(unit, NO_DAYS),
		// Asked anew every time somebody opens the forecast.
		gcTime: 0,
	});
	return data ?? null;
}

/** The Throughput of a period, or nothing asked while there is no period. */
export function useThroughputOfPeriod(
	unit: UnitAsked,
	period: DayRange | null,
	isFiltered: boolean,
) {
	const read = isFiltered ? filteredThroughputRead : throughputRead;
	return useQuery<RunChartData>({
		...read.live(unit, period ?? NO_DAYS),
		enabled: period !== null,
		// Nothing is kept: a period somebody comes back to is asked for again.
		gcTime: 0,
	});
}
