import { useState } from "react";
import { useChartChoice } from "../../../../components/Common/Charts/chartSettings";
import {
	DEFAULT_PROCESS_BEHAVIOR_METRIC_TYPE,
	type ProcessBehaviorMetricType,
} from "../../../../models/Metrics/ProcessBehaviorSnapshot";
import PbcOverTimeWidget from "../../../../pages/Common/MetricsView/PbcOverTimeWidget";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import { processBehaviourOverTimeReads } from "../../reads/processBehaviourOverTimeRead";
import { type ChartUnit, hasSizedItems, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";
import { useChosenRecord } from "./useChosenRecord";

export type ProcessBehaviourOverTimeSettings = {
	readonly metricType: ProcessBehaviorMetricType;
	readonly onMetricTypeChange?: (metricType: ProcessBehaviorMetricType) => void;
};

export const processBehaviourOverTimeChartReads = [
	processBehaviourOverTimeReads[DEFAULT_PROCESS_BEHAVIOR_METRIC_TYPE],
] as const;

export function useProcessBehaviourOverTimeChart(
	unit: ChartUnit,
	range: DayRange,
	{ metricType, onMetricTypeChange }: ProcessBehaviourOverTimeSettings,
): ChartView {
	const isOnThisLevel = metricType !== "FeatureSize" || hasSizedItems(unit);
	const { answer, progress, hasContentToDim } = useChosenRecord(
		processBehaviourOverTimeReads[metricType],
		unit,
		range,
		isOnThisLevel,
	);

	return {
		status: isOnThisLevel ? queriesStateOf([progress], true).status : "ready",
		hasContentToDim,
		body: (
			<PbcOverTimeWidget
				series={isOnThisLevel ? answer : []}
				metricType={metricType}
				onMetricTypeChange={onMetricTypeChange}
				ownerType={ownerKindOf(unit)}
			/>
		),
	};
}

export function useProcessBehaviourOverTimeWithMetric(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const [metricType, setMetricType] = useChartChoice(
		"metric",
		useState<ProcessBehaviorMetricType>(DEFAULT_PROCESS_BEHAVIOR_METRIC_TYPE),
	);
	return useProcessBehaviourOverTimeChart(unit, range, {
		metricType,
		onMetricTypeChange: setMetricType,
	});
}
