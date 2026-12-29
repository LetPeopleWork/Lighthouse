import { Typography } from "@mui/material";
import { useState } from "react";
import { useChartChoice } from "../../../../components/Common/Charts/chartSettings";
import { useLicenseRestrictions } from "../../../../hooks/useLicenseRestrictions";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { useTerminology } from "../../../../services/TerminologyContext";
import type { DayRange } from "../../reads/metricRead";
import type { ChartUnit } from "../chartUnit";
import { StandAlone } from "../StandAlone";
import type { ChartView, StandAloneChartProps } from "../standAloneChart";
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
		useState(true),
	);
	const { getTerm } = useTerminology();
	const isLicenseOnItsWay = useLicenseRestrictions().status === "loading";
	const chosen =
		definitionId === null
			? null
			: unit.cycleTimeDefinitions?.find(({ id }) => id === definitionId);
	// The Metrics tab goes back to the default by itself; a report has to say what it cannot show.
	const isLost =
		setDefinitionId === undefined &&
		definitionId !== null &&
		(chosen === undefined || chosen?.isValid === false);
	const view = useCycleTimeScatterplot(unit, range, {
		definitionId: isLost ? null : definitionId,
		onDefinitionChange: setDefinitionId,
		hideOutliers,
		onHideOutliersChange: setHideOutliers,
	});
	if (!isLost) return view;

	const cycleTime = getTerm(TERMINOLOGY_KEYS.CYCLE_TIME);
	if (isLicenseOnItsWay) {
		return { ...view, status: "loading", hasContentToDim: false, body: null };
	}
	return {
		...view,
		status: "ready",
		isIncomplete: false,
		body: (
			<Typography variant="body2" color="text.secondary">
				{chosen
					? `The ${cycleTime} "${chosen.name}" cannot be worked out until its states are fixed.`
					: `The ${cycleTime} chosen for this section no longer exists.`}
			</Typography>
		),
	};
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
