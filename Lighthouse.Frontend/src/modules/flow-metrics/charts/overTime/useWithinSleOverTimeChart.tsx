import { useState } from "react";
import { useChartChoice } from "../../../../components/Common/Charts/chartSettings";
import type { WithinSleHorizon } from "../../../../models/Metrics/WithinSleOverTime";
import WithinSleOverTimeWidget from "../../../../pages/Common/MetricsView/WithinSleOverTimeWidget";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import { withinSleOverTimeReads } from "../../reads/withinSleOverTimeRead";
import type { ChartUnit } from "../chartUnit";
import type { ChartView } from "../standAloneChart";
import { useChosenRecord } from "./useChosenRecord";

export type WithinSleOverTimeSettings = {
	readonly horizon: WithinSleHorizon;
	readonly onHorizonChange?: (horizon: WithinSleHorizon) => void;
};

export const withinSleOverTimeChartReads = [
	withinSleOverTimeReads[30],
] as const;

export function useWithinSleOverTimeChart(
	unit: ChartUnit,
	range: DayRange,
	{ horizon, onHorizonChange }: WithinSleOverTimeSettings,
): ChartView {
	const { answer, progress, hasContentToDim } = useChosenRecord(
		withinSleOverTimeReads[horizon],
		unit,
		range,
	);

	return {
		status: queriesStateOf([progress], true).status,
		hasContentToDim,
		body: (
			<WithinSleOverTimeWidget
				answer={answer}
				horizon={horizon}
				onHorizonChange={onHorizonChange}
			/>
		),
	};
}

export function useWithinSleOverTimeWithHorizon(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const [horizon, setHorizon] = useChartChoice(
		"horizonDays",
		useState<WithinSleHorizon>(30),
	);
	return useWithinSleOverTimeChart(unit, range, {
		horizon,
		onHorizonChange: setHorizon,
	});
}
