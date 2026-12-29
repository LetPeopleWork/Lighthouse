import { Grid } from "@mui/material";
import dayjs from "dayjs";
import type React from "react";
import { useCallback, useContext, useEffect, useRef, useState } from "react";
import InputGroup from "../../../components/Common/InputGroup/InputGroup";
import { useErrorSnackbar } from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { useDebouncedRevisionRun } from "../../../hooks/useDebouncedRevisionRun";
import type { BacktestResult } from "../../../models/Forecasts/BacktestResult";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import type { Team } from "../../../models/Team/Team";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import {
	unitAskedOf,
	useForecastInputCandidates,
} from "../../../modules/flow-metrics";
import {
	ManualForecaster,
	NewItemForecaster,
	useManualForecast,
	useNewItemForecast,
} from "../../../modules/forecasting";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { useTerminology } from "../../../services/TerminologyContext";
import BacktestForecaster, { type HistoricalMode } from "./BacktestForecaster";
import ForecastRealityCheck from "./ForecastRealityCheck";

interface TeamForecastViewProps {
	team: Team;
}

const TeamForecastView: React.FC<TeamForecastViewProps> = ({ team }) => {
	const unit = unitAskedOf(team, TEAM_LEVEL);
	const forecastInputCandidates = useForecastInputCandidates(unit);
	const [hasForecastFilter, setHasForecastFilter] = useState<boolean>(false);
	const [applyBacktestFilterOverride, setApplyBacktestFilterOverride] =
		useState<boolean>(true);

	const manualForecast = useManualForecast(unit, hasForecastFilter);
	const newItemForecast = useNewItemForecast(unit);

	const [backtestResult, setBacktestResult] = useState<BacktestResult | null>(
		null,
	);

	const [backtestStartDate, setBacktestStartDate] =
		useState<dayjs.Dayjs | null>(() => dayjs().subtract(31, "day"));
	const [backtestEndDate, setBacktestEndDate] = useState<dayjs.Dayjs | null>(
		() => dayjs().subtract(1, "day"),
	);
	const [backtestHistoricalMode, setBacktestHistoricalMode] =
		useState<HistoricalMode>("rolling");
	const [backtestHistoricalWindowDays, setBacktestHistoricalWindowDays] =
		useState<number | "">("");
	const [
		backtestHistoricalFixedStartDate,
		setBacktestHistoricalFixedStartDate,
	] = useState<dayjs.Dayjs | null>(() => dayjs().subtract(90, "day"));
	const [backtestHistoricalFixedEndDate, setBacktestHistoricalFixedEndDate] =
		useState<dayjs.Dayjs | null>(() => dayjs().subtract(60, "day"));
	const [backtestForecastRevision, setBacktestForecastRevision] = useState(0);
	const backtestRequestSeqRef = useRef(0);

	const { forecastService, unitService } = useContext(ApiServiceContext);
	const { showError } = useErrorSnackbar();

	useEffect(() => {
		if (!team?.id || !unitService) {
			return;
		}

		let cancelled = false;
		unitService
			.getUnitSettings(TEAM_LEVEL, team.id)
			.then((settings) => {
				if (cancelled) return;
				const json = settings.forecastFilterRuleSetJson;
				if (!json || json.trim() === "") {
					setHasForecastFilter(false);
					return;
				}
				try {
					const parsed = JSON.parse(json) as {
						conditions?: unknown[];
					};
					setHasForecastFilter((parsed.conditions ?? []).length > 0);
				} catch {
					setHasForecastFilter(false);
				}
			})
			.catch(() => {
				setHasForecastFilter(false);
			});

		return () => {
			cancelled = true;
		};
	}, [team?.id, unitService]);

	useEffect(() => {
		if (team.useFixedDatesForThroughput) {
			setBacktestHistoricalMode("dateRange");
			setBacktestHistoricalFixedStartDate(dayjs(team.throughputStartDate));
			setBacktestHistoricalFixedEndDate(dayjs(team.throughputEndDate));
		} else {
			setBacktestHistoricalMode("rolling");
		}
	}, [team]);

	const { getTerm } = useTerminology();
	const teamTerm = getTerm(TERMINOLOGY_KEYS.TEAM);
	const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);

	const runBacktest = useCallback(async () => {
		if (!team?.id || !backtestStartDate || !backtestEndDate) {
			return;
		}

		let historicalStartDate: Date;
		let historicalEndDate: Date;

		if (
			backtestHistoricalMode === "dateRange" &&
			backtestHistoricalFixedStartDate &&
			backtestHistoricalFixedEndDate
		) {
			historicalStartDate = backtestHistoricalFixedStartDate.toDate();
			historicalEndDate = backtestHistoricalFixedEndDate.toDate();
		} else {
			const effectiveWindow =
				typeof backtestHistoricalWindowDays === "number" &&
				Number.isFinite(backtestHistoricalWindowDays)
					? backtestHistoricalWindowDays
					: 30;
			historicalEndDate = backtestStartDate.subtract(1, "day").toDate();
			historicalStartDate = backtestStartDate
				.subtract(effectiveWindow, "day")
				.toDate();
		}

		const seq = ++backtestRequestSeqRef.current;

		try {
			const filterOverride = hasForecastFilter
				? applyBacktestFilterOverride
				: undefined;
			const result = await forecastService.runBacktest(
				team.id,
				backtestStartDate.toDate(),
				backtestEndDate.toDate(),
				historicalStartDate,
				historicalEndDate,
				filterOverride,
			);
			if (seq === backtestRequestSeqRef.current) {
				setBacktestResult(result);
			}
		} catch (error) {
			if (seq === backtestRequestSeqRef.current) {
				const errorMessage =
					error instanceof Error
						? error.message
						: "Failed to run backtest. Please try again.";
				showError(errorMessage);
			}
		}
	}, [
		team?.id,
		forecastService,
		showError,
		backtestStartDate,
		backtestEndDate,
		backtestHistoricalMode,
		backtestHistoricalWindowDays,
		backtestHistoricalFixedStartDate,
		backtestHistoricalFixedEndDate,
		hasForecastFilter,
		applyBacktestFilterOverride,
	]);

	useDebouncedRevisionRun(backtestForecastRevision, runBacktest);

	const handleBacktestInputChange = useCallback((complete: boolean) => {
		if (!complete) {
			setBacktestResult(null);
			return;
		}

		setBacktestForecastRevision((revision) => revision + 1);
	}, []);

	return (
		<Grid container spacing={3}>
			<InputGroup title={`${teamTerm} Forecast`}>
				<ManualForecaster
					{...manualForecast}
					forecastInputCandidates={forecastInputCandidates}
				/>
			</InputGroup>
			<InputGroup title={`New ${workItemsTerm} Creation Forecast`}>
				<NewItemForecaster
					{...newItemForecast}
					workItemTypes={team.workItemTypes || []}
				/>
			</InputGroup>
			<InputGroup title="Forecast Backtesting">
				<BacktestForecaster
					team={team}
					backtestResult={backtestResult}
					onClearBacktestResult={() => setBacktestResult(null)}
					hasForecastFilter={hasForecastFilter}
					applyFilterOverride={applyBacktestFilterOverride}
					onApplyFilterOverrideChange={setApplyBacktestFilterOverride}
					startDate={backtestStartDate}
					endDate={backtestEndDate}
					historicalMode={backtestHistoricalMode}
					historicalWindowDays={backtestHistoricalWindowDays}
					historicalFixedStartDate={backtestHistoricalFixedStartDate}
					historicalFixedEndDate={backtestHistoricalFixedEndDate}
					onStartDateChange={setBacktestStartDate}
					onEndDateChange={setBacktestEndDate}
					onHistoricalModeChange={setBacktestHistoricalMode}
					onHistoricalWindowDaysChange={setBacktestHistoricalWindowDays}
					onHistoricalFixedStartDateChange={setBacktestHistoricalFixedStartDate}
					onHistoricalFixedEndDateChange={setBacktestHistoricalFixedEndDate}
					onInputChange={handleBacktestInputChange}
					realityCheck={
						<ForecastRealityCheck
							teamId={team.id}
							applyFilterOverride={
								hasForecastFilter ? applyBacktestFilterOverride : undefined
							}
						/>
					}
				/>
			</InputGroup>
		</Grid>
	);
};

export default TeamForecastView;
