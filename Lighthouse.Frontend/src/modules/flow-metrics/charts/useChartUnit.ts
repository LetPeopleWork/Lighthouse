import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { useContext } from "react";
import { parseForecastFilterConditions } from "../../../components/Common/Charts/ThroughputChart/forecastFilterConditions";
import { useLevelItemWords } from "../../../hooks/useLevelItemWords";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { metricsQueryOptions } from "../../../hooks/useMetricsQuery";
import { parseRuleSet } from "../../../models/WorkItemRules";
import {
	fetchKeyStateOf,
	type WidgetStatus,
} from "../../../pages/Common/MetricsView/widgetStatus";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type {
	IUnitService,
	UnitSettingsOfLevel,
} from "../../../services/Api/UnitService";
import {
	type ChartUnit,
	chartUnitOf,
	hasStaleConfigOf,
	offeredCycleTimes,
	type UnitKey,
} from "./chartUnit";

const hasThroughputFilter = (settings: UnitSettingsOfLevel<number>): boolean =>
	"forecastFilterRuleSetJson" in settings &&
	parseForecastFilterConditions(settings.forecastFilterRuleSetJson).length > 0;

const readUnit = async (
	unitService: IUnitService,
	{ level, number }: UnitKey,
) => {
	const [entity, settings] = await Promise.all([
		unitService.getUnit(level, number),
		unitService.getUnitSettings(level, number),
	]);
	if (entity === null) {
		throw new Error(`There is no unit ${number} on level ${level}.`);
	}
	return {
		entity,
		level,
		featureWip: "featureWip" in entity ? Number(entity.featureWip) : undefined,
		hasThroughputFilter: hasThroughputFilter(settings),
		doingStates: settings.doingStates,
		hasStaleConfig: hasStaleConfigOf(settings),
		cycleTimeDefinitions: settings.cycleTimeDefinitions,
		waitStates: settings.waitStates,
		stateMappings: settings.stateMappings,
		hasBlockedConfig:
			(parseRuleSet(settings.blockedRuleSetJson)?.conditions.length ?? 0) > 0,
		blockedStalenessThresholdDays: settings.blockedStalenessThresholdDays,
	};
};

/** The unit a chart is drawn for, read from the server; the one before it until the new one has arrived. */
export function useChartUnit(unit: UnitKey): {
	readonly unit: ChartUnit | null;
	readonly status: WidgetStatus;
} {
	const { unitService } = useContext(ApiServiceContext);
	const wordsOfLevel = useLevelItemWords();
	const { licenseStatus } = useLicenseRestrictions();
	const query = useQuery({
		...metricsQueryOptions,
		queryKey: [
			"flowMetrics",
			"unit",
			{ level: unit.level, number: unit.number },
		],
		queryFn: async () => {
			try {
				return await readUnit(unitService, unit);
			} catch (error) {
				console.error("Error reading the unit of a chart:", error);
				throw error;
			}
		},
		placeholderData: keepPreviousData,
	});

	return {
		unit: query.data
			? chartUnitOf(query.data.entity, query.data.level, {
					itemsWord: wordsOfLevel(query.data.level).itemPlural,
					hasThroughputFilter: query.data.hasThroughputFilter,
					featureWip: query.data.featureWip,
					doingStates: query.data.doingStates,
					hasStaleConfig: query.data.hasStaleConfig,
					waitStates: query.data.waitStates,
					stateMappings: query.data.stateMappings,
					hasBlockedConfig: query.data.hasBlockedConfig,
					blockedStalenessThresholdDays:
						query.data.blockedStalenessThresholdDays,
					cycleTimeDefinitions: offeredCycleTimes(
						query.data.cycleTimeDefinitions,
						licenseStatus?.canUsePremiumFeatures ?? false,
					),
				})
			: null,
		status: fetchKeyStateOf([query], true).status,
	};
}
