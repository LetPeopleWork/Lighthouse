import dayjs from "dayjs";
import { useCallback, useEffect, useMemo, useState } from "react";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import type { Team } from "../../../models/Team/Team";
import { unitAskedOf } from "../../flow-metrics";
import { askBacktest } from "../reads/backtestRead";
import { filterChoiceOf } from "../reads/filterChoice";
import type { ForecastedUnit } from "../reads/forecastedUnit";
import { useForecastRun } from "../useForecastRun";
import type { HistoricalMode } from "./BacktestForecaster";

const FAILURE = "Failed to run backtest. Please try again.";

type BacktestInput = {
	readonly startDate: dayjs.Dayjs;
	readonly endDate: dayjs.Dayjs;
	readonly historyStart: dayjs.Dayjs;
	readonly historyEnd: dayjs.Dayjs;
	readonly applyFilter: boolean | undefined;
};

// Only here are the picked days written as days, so a half typed one is a failure of the run that is told.
const askForPicked = (unit: ForecastedUnit, input: BacktestInput) =>
	askBacktest(unit, {
		startDate: input.startDate.toDate(),
		endDate: input.endDate.toDate(),
		historicalStartDate: input.historyStart.toDate(),
		historicalEndDate: input.historyEnd.toDate(),
		filter: filterChoiceOf(input.applyFilter),
	});

/** The state behind the form of the backtest. What it returns is handed to the form. */
export function useBacktest(leafUnit: Team, hasForecastFilter: boolean) {
	const [startDate, setStartDate] = useState<dayjs.Dayjs | null>(() =>
		dayjs().subtract(31, "day"),
	);
	const [endDate, setEndDate] = useState<dayjs.Dayjs | null>(() =>
		dayjs().subtract(1, "day"),
	);
	const [historicalMode, setHistoricalMode] =
		useState<HistoricalMode>("rolling");
	const [windowDays, setWindowDays] = useState<number | "">("");
	const [fixedStartDate, setFixedStartDate] = useState<dayjs.Dayjs | null>(() =>
		dayjs().subtract(90, "day"),
	);
	const [fixedEndDate, setFixedEndDate] = useState<dayjs.Dayjs | null>(() =>
		dayjs().subtract(60, "day"),
	);
	const [applyFilterOverride, setApplyFilterOverride] = useState(true);
	// Nothing is asked before the reader has changed something, and each complete change asks again.
	const [changes, setChanges] = useState(0);

	useEffect(() => {
		if (leafUnit.useFixedDatesForThroughput) {
			setHistoricalMode("dateRange");
			setFixedStartDate(dayjs(leafUnit.throughputStartDate));
			setFixedEndDate(dayjs(leafUnit.throughputEndDate));
		} else {
			setHistoricalMode("rolling");
		}
	}, [leafUnit]);

	const applyFilter = hasForecastFilter ? applyFilterOverride : undefined;

	const input = useMemo<BacktestInput | null>(() => {
		if (changes === 0 || !startDate || !endDate) return null;
		const picked = { startDate, endDate, applyFilter };
		if (historicalMode === "dateRange") {
			return fixedStartDate && fixedEndDate
				? { ...picked, historyStart: fixedStartDate, historyEnd: fixedEndDate }
				: null;
		}
		return typeof windowDays === "number" && windowDays > 0
			? {
					...picked,
					historyStart: startDate.subtract(windowDays, "day"),
					historyEnd: startDate.subtract(1, "day"),
				}
			: null;
	}, [
		changes,
		startDate,
		endDate,
		historicalMode,
		windowDays,
		fixedStartDate,
		fixedEndDate,
		applyFilter,
	]);

	const { kept, clear } = useForecastRun({
		unit: unitAskedOf(leafUnit, TEAM_LEVEL),
		input,
		ask: askForPicked,
		failureMessage: FAILURE,
	});

	const onInputChange = useCallback((complete: boolean) => {
		if (complete) setChanges((count) => count + 1);
	}, []);

	return {
		backtestResult: kept?.result ?? null,
		onClearBacktestResult: clear,
		applyFilterOverride,
		onApplyFilterOverrideChange: setApplyFilterOverride,
		startDate,
		endDate,
		historicalMode,
		historicalWindowDays: windowDays,
		historicalFixedStartDate: fixedStartDate,
		historicalFixedEndDate: fixedEndDate,
		onStartDateChange: setStartDate,
		onEndDateChange: setEndDate,
		onHistoricalModeChange: setHistoricalMode,
		onHistoricalWindowDaysChange: setWindowDays,
		onHistoricalFixedStartDateChange: setFixedStartDate,
		onHistoricalFixedEndDateChange: setFixedEndDate,
		onInputChange,
	};
}
