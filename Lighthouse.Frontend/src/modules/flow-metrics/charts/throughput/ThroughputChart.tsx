import { useState } from "react";
import WidgetShell from "../../../../pages/Common/MetricsView/WidgetShell";
import {
	combineWidgetStatuses,
	type WidgetStatus,
} from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import type { ChartUnit } from "../chartUnit";
import type { StandAloneChartProps } from "../standAloneChart";
import { useChartUnit } from "../useChartUnit";
import { useThroughputChart } from "./useThroughputChart";

const WIDGET_KEY = "throughput";

type ChartOfUnitProps = {
	readonly unit: ChartUnit;
	readonly unitStatus: WidgetStatus;
	readonly range: DayRange;
};

const ThroughputOfUnit = ({ unit, unitStatus, range }: ChartOfUnitProps) => {
	const [filtered, setFiltered] = useState(false);
	const { body, status, ...chart } = useThroughputChart(unit, range, {
		filtered,
		onFilteredChange: setFiltered,
	});
	return (
		<WidgetShell
			widgetKey={WIDGET_KEY}
			{...chart}
			status={combineWidgetStatuses([unitStatus, status])}
		>
			{body}
		</WidgetShell>
	);
};

/** The throughput of a unit in a range, for any page: it finds out the rest itself. */
const ThroughputChart = ({ unit, range }: StandAloneChartProps) => {
	const chartUnit = useChartUnit(unit);
	if (chartUnit.unit === null) {
		return (
			<WidgetShell widgetKey={WIDGET_KEY} status={chartUnit.status}>
				{null}
			</WidgetShell>
		);
	}
	return (
		<ThroughputOfUnit
			unit={chartUnit.unit}
			unitStatus={chartUnit.status}
			range={range}
		/>
	);
};

export default ThroughputChart;
