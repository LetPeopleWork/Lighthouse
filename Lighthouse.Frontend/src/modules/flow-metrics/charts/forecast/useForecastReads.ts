import { useQuery } from "@tanstack/react-query";
import type { IForecastInputCandidates } from "../../../../models/Forecasts/ForecastInputCandidates";
import type { RunChartData } from "../../../../models/Metrics/RunChartData";
import { formatLocalDate } from "../../../../utils/date/localDate";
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
function useThroughputOfPeriod(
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

const periodOf = (from: Date, to: Date): DayRange => ({
	from: formatLocalDate(from),
	to: formatLocalDate(to),
});

/** The first and the last day of a backtest's period and of the history it learned from. */
type BacktestPeriods = {
	readonly startDate: Date;
	readonly endDate: Date;
	readonly historicalStartDate: Date;
	readonly historicalEndDate: Date;
};

/** The Throughput of both periods of a backtest. They are shown together, so one failure is the failure of both. */
export function useThroughputOfBacktest(
	unit: UnitAsked,
	backtest: BacktestPeriods | null,
	isFiltered: boolean,
) {
	const historical = useThroughputOfPeriod(
		unit,
		backtest &&
			periodOf(backtest.historicalStartDate, backtest.historicalEndDate),
		isFiltered,
	);
	const actual = useThroughputOfPeriod(
		unit,
		backtest && periodOf(backtest.startDate, backtest.endDate),
		isFiltered,
	);
	const failure = historical.error ?? actual.error;
	const isLoading =
		backtest !== null &&
		failure === null &&
		(historical.isPending || actual.isPending);
	const bothThere = failure === null && !isLoading;
	return {
		historical: bothThere ? (historical.data ?? null) : null,
		actual: bothThere ? (actual.data ?? null) : null,
		isLoading,
		errorMessage: failure?.message ?? null,
	};
}
