import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { useContext } from "react";
import { parseForecastFilterConditions } from "../../../components/Common/Charts/ThroughputChart/forecastFilterConditions";
import { metricsQueryOptions } from "../../../hooks/metricsQuery";
import { useLevelItemWords } from "../../../hooks/useLevelItemWords";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { parseRuleSet } from "../../../models/WorkItemRules";
import {
	queriesStateOf,
	type WidgetStatus,
} from "../../../pages/Common/MetricsView/widgetStatus";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type {
	IUnitService,
	UnitSettingsOfLevel,
} from "../../../services/Api/UnitService";
import { askWhileWanted } from "../reads/metricRead";
import { answeredSince, usePrintedSince } from "../reads/printedSince";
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
		hasEstimates:
			"estimationAdditionalFieldDefinitionId" in settings &&
			settings.estimationAdditionalFieldDefinitionId != null,
		waitStates: settings.waitStates,
		stateMappings: settings.stateMappings,
		hasBlockedConfig:
			(parseRuleSet(settings.blockedRuleSetJson)?.conditions.length ?? 0) > 0,
		blockedStalenessThresholdDays: settings.blockedStalenessThresholdDays,
	};
};

/** The unit a chart is drawn for, read from the server; on screen the one before it until the new one has arrived. */
export function useChartUnit(unit: UnitKey): {
	readonly unit: ChartUnit | null;
	readonly status: WidgetStatus;
} {
	const { unitService } = useContext(ApiServiceContext);
	const wordsOfLevel = useLevelItemWords();
	const { licenseStatus } = useLicenseRestrictions();
	const printedSince = usePrintedSince();
	const queryKey = [
		"flowMetrics",
		"unit",
		{ level: unit.level, number: unit.number },
	];
	const ask = async () => {
		try {
			return await readUnit(unitService, unit);
		} catch (error) {
			console.error("Error reading the unit of a chart:", error);
			throw error;
		}
	};
	const asked = useQuery({
		...metricsQueryOptions,
		...(printedSince === null
			? { queryKey, queryFn: ask, placeholderData: keepPreviousData }
			: {
					queryKey: [...queryKey, "print"],
					queryFn: askWhileWanted(ask),
					refetchOnMount: "always" as const,
				}),
	});
	const query = answeredSince(asked, printedSince);

	return {
		unit: query.data
			? chartUnitOf(query.data.entity, query.data.level, {
					itemsWord: wordsOfLevel(query.data.level).itemPlural,
					hasThroughputFilter: query.data.hasThroughputFilter,
					featureWip: query.data.featureWip,
					doingStates: query.data.doingStates,
					hasStaleConfig: query.data.hasStaleConfig,
					hasEstimates: query.data.hasEstimates,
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
		status: queriesStateOf([query], true).status,
	};
}
