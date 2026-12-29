import { useState } from "react";
import { useChartChoice } from "../../../../components/Common/Charts/chartSettings";
import type { PercentilesSelection } from "../../../../models/Metrics/PercentilesOverTimeSnapshot";
import PercentilesOverTimeWidget from "../../../../pages/Common/MetricsView/PercentilesOverTimeWidget";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import { percentilesOverTimeReads } from "../../reads/percentilesOverTimeRead";
import type { ChartUnit } from "../chartUnit";
import type { ChartView } from "../standAloneChart";
import { useChosenRecord } from "./useChosenRecord";

export type PercentilesOverTimeSettings = {
	readonly selection: PercentilesSelection;
	readonly onSelectionChange?: (selection: PercentilesSelection) => void;
};

export const percentilesOverTimeChartReads = [
	percentilesOverTimeReads[30],
] as const;

export function usePercentilesOverTimeChart(
	unit: ChartUnit,
	range: DayRange,
	{ selection, onSelectionChange }: PercentilesOverTimeSettings,
): ChartView {
	const { answer, progress, hasContentToDim } = useChosenRecord(
		percentilesOverTimeReads[selection],
		unit,
		range,
	);

	return {
		status: queriesStateOf([progress], true).status,
		hasContentToDim,
		body: (
			<PercentilesOverTimeWidget
				series={answer}
				selection={selection}
				onSelectionChange={onSelectionChange}
			/>
		),
	};
}

export function usePercentilesOverTimeWithSelection(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const [selection, setSelection] = useChartChoice(
		"percentilesOf",
		useState<PercentilesSelection>(30),
	);
	return usePercentilesOverTimeChart(unit, range, {
		selection,
		onSelectionChange: setSelection,
	});
}
