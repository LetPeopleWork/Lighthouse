import { useState } from "react";
import { TEAM_LEVEL } from "../../../../models/Mapping/UnitLevel";
import {
	DEFAULT_PROCESS_BEHAVIOR_METRIC_TYPE,
	type ProcessBehaviorMetricType,
} from "../../../../models/Metrics/ProcessBehaviorSnapshot";
import PbcOverTimeWidget from "../../../../pages/Common/MetricsView/PbcOverTimeWidget";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import { processBehaviourOverTimeReads } from "../../reads/processBehaviourOverTimeRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";
import { useChosenRecord } from "./useChosenRecord";

export type ProcessBehaviourOverTimeSettings = {
	readonly metricType: ProcessBehaviorMetricType;
	readonly onMetricTypeChange: (metricType: ProcessBehaviorMetricType) => void;
};

export const processBehaviourOverTimeChartReads = [
	processBehaviourOverTimeReads[DEFAULT_PROCESS_BEHAVIOR_METRIC_TYPE],
] as const;

export function useProcessBehaviourOverTimeChart(
	unit: ChartUnit,
	range: DayRange,
	{ metricType, onMetricTypeChange }: ProcessBehaviourOverTimeSettings,
): ChartView {
	// A unit on the lowest level has nothing below its items, so there is no size to record.
	const isOnThisLevel = !(
		metricType === "FeatureSize" && unit.level === TEAM_LEVEL
	);
	const { answer, progress, hasContentToDim } = useChosenRecord(
		processBehaviourOverTimeReads[metricType],
		unit,
		range,
		isOnThisLevel,
	);

	return {
		status: isOnThisLevel ? fetchKeyStateOf([progress], true).status : "ready",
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
	const [metricType, setMetricType] = useState<ProcessBehaviorMetricType>(
		DEFAULT_PROCESS_BEHAVIOR_METRIC_TYPE,
	);
	return useProcessBehaviourOverTimeChart(unit, range, {
		metricType,
		onMetricTypeChange: setMetricType,
	});
}
