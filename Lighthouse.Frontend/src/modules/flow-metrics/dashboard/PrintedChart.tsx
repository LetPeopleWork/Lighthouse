import { useEffect } from "react";
import {
	combineWidgetStatuses,
	type WidgetStatus,
} from "../../../pages/Common/MetricsView/widgetStatus";
import type { ChartUnit, UnitKey } from "../charts/chartUnit";
import { useChartUnit } from "../charts/useChartUnit";
import type { DayRange } from "../reads/metricRead";
import { type ChartWidgetDefinition, chartWidgets } from "./chartWidgets";
import type { LargeChartKey } from "./largeCharts";
import { WordsOfUnit } from "./WordsOfUnit";

type Tell = {
	/** Hears how far the chart is, each time that changes. */
	readonly tell: (status: WidgetStatus) => void;
};

const Told = ({ status, tell }: Tell & { readonly status: WidgetStatus }) => {
	useEffect(() => tell(status), [status, tell]);
	return null;
};

type DrawnChartProps = Tell & {
	readonly chart: LargeChartKey;
	readonly unit: ChartUnit;
	readonly unitStatus: WidgetStatus;
	readonly range: DayRange;
};

const DrawnChart = ({
	chart,
	unit,
	unitStatus,
	range,
	tell,
}: DrawnChartProps) => {
	const useChart: ChartWidgetDefinition["useChart"] =
		chartWidgets[chart].useChart;
	const { status, body, isIncomplete = false } = useChart(unit, range);
	return (
		<>
			{body}
			<Told
				status={combineWidgetStatuses([
					unitStatus,
					status,
					isIncomplete ? "error" : "ready",
				])}
				tell={tell}
			/>
		</>
	);
};

type PrintedChartProps = Tell & {
	readonly chart: LargeChartKey;
	readonly unit: UnitKey;
	readonly range: DayRange;
};

/**
 * A large chart on paper: only what the chart draws itself, its title included. It asks at once wherever on the page it stands,
 * and whoever prints it hears how far it is. A chart that lacks something counts as failed, because paper cannot say so.
 */
export const PrintedChart = ({
	chart,
	unit,
	range,
	tell,
}: PrintedChartProps) => {
	const { unit: chartUnit, status } = useChartUnit(unit);
	return (
		<WordsOfUnit level={unit.level}>
			{chartUnit === null ? (
				<Told status={status} tell={tell} />
			) : (
				<DrawnChart
					chart={chart}
					unit={chartUnit}
					unitStatus={status}
					range={range}
					tell={tell}
				/>
			)}
		</WordsOfUnit>
	);
};
