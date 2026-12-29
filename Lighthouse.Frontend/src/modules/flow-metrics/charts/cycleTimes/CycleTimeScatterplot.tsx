import { useState } from "react";
import {
	AT_FIRST,
	useChartChoice,
} from "../../../../components/Common/Charts/chartSettings";
import type { DayRange } from "../../reads/metricRead";
import type { ChartUnit } from "../chartUnit";
import { StandAlone } from "../StandAlone";
import type { ChartView, StandAloneChartProps } from "../standAloneChart";
import { cycleTimeAskedFor, useCycleTimeStillThere } from "../useLostSource";
import { useCycleTimeScatterplot } from "./useCycleTimeScatterplot";

/** The chart with its own choice of Cycle Time and of what happens to outliers, which are hidden again every time it opens. */
export function useCycleTimeScatterplotWithChoices(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const [definitionId, setDefinitionId] = useChartChoice(
		"namedCycleTime",
		useState<number | null>(null),
	);
	const [hideOutliers, setHideOutliers] = useChartChoice(
		"hideOutliers",
		useState(AT_FIRST.hideOutliers),
	);
	// The Metrics tab goes back to the default by itself; a report asks for what it was set to.
	const askedFor = setDefinitionId === undefined ? definitionId : null;
	const { isLost } = cycleTimeAskedFor(unit, askedFor);
	const view = useCycleTimeScatterplot(unit, range, {
		definitionId: isLost ? null : definitionId,
		onDefinitionChange: setDefinitionId,
		hideOutliers,
		onHideOutliersChange: setHideOutliers,
	});
	return useCycleTimeStillThere(view, askedFor, unit);
}

/** The Cycle Times of a unit's closed items in a range, for any page. */
const CycleTimeScatterplot = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="cycleScatter"
		useChart={useCycleTimeScatterplotWithChoices}
	/>
);

export default CycleTimeScatterplot;
