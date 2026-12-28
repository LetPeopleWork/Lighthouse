import WidgetShell from "../../../pages/Common/MetricsView/WidgetShell";
import {
	combineWidgetStatuses,
	type WidgetStatus,
} from "../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../reads/metricRead";
import type { ChartUnit } from "./chartUnit";
import type { ChartView, StandAloneChartProps } from "./standAloneChart";
import { useChartUnit } from "./useChartUnit";

type WidgetOfUnit = {
	readonly widgetKey: string;
	readonly useChart: (unit: ChartUnit, range: DayRange) => ChartView;
};

type FramedProps = WidgetOfUnit & {
	readonly unit: ChartUnit;
	readonly unitStatus: WidgetStatus;
	readonly range: DayRange;
};

const Framed = ({
	widgetKey,
	useChart,
	unit,
	unitStatus,
	range,
}: FramedProps) => {
	const { body, status, ...chart } = useChart(unit, range);
	return (
		<WidgetShell
			widgetKey={widgetKey}
			{...chart}
			status={combineWidgetStatuses([unitStatus, status])}
		>
			{body}
		</WidgetShell>
	);
};

/** A chart for any page: given which unit and which days, it finds out the rest itself. */
export const StandAlone = ({
	unit,
	range,
	...widget
}: StandAloneChartProps & WidgetOfUnit) => {
	const chartUnit = useChartUnit(unit);
	if (chartUnit.unit === null) {
		return (
			<WidgetShell widgetKey={widget.widgetKey} status={chartUnit.status}>
				{null}
			</WidgetShell>
		);
	}
	return (
		<Framed
			{...widget}
			unit={chartUnit.unit}
			unitStatus={chartUnit.status}
			range={range}
		/>
	);
};
