import { Grid } from "@mui/material";
import type React from "react";
import { useContext, useEffect, useState } from "react";
import InputGroup from "../../../components/Common/InputGroup/InputGroup";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import type { Team } from "../../../models/Team/Team";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import {
	unitAskedOf,
	useForecastInputCandidates,
} from "../../../modules/flow-metrics";
import {
	BacktestForecaster,
	ForecastRealityCheck,
	ManualForecaster,
	NewItemForecaster,
	useBacktest,
	useManualForecast,
	useNewItemForecast,
} from "../../../modules/forecasting";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { useTerminology } from "../../../services/TerminologyContext";

interface TeamForecastViewProps {
	team: Team;
}

const TeamForecastView: React.FC<TeamForecastViewProps> = ({ team }) => {
	const unit = unitAskedOf(team, TEAM_LEVEL);
	const forecastInputCandidates = useForecastInputCandidates(unit);
	const [hasForecastFilter, setHasForecastFilter] = useState<boolean>(false);
	const manualForecast = useManualForecast(unit, hasForecastFilter);
	const newItemForecast = useNewItemForecast(unit);

	const backtest = useBacktest(team, hasForecastFilter);

	const { unitService } = useContext(ApiServiceContext);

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

	const { getTerm } = useTerminology();
	const teamTerm = getTerm(TERMINOLOGY_KEYS.TEAM);
	const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);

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
					{...backtest}
					team={team}
					hasForecastFilter={hasForecastFilter}
					realityCheck={
						<ForecastRealityCheck
							teamId={team.id}
							unitName={team.name}
							applyFilterOverride={
								hasForecastFilter ? backtest.applyFilterOverride : undefined
							}
						/>
					}
				/>
			</InputGroup>
		</Grid>
	);
};

export default TeamForecastView;
