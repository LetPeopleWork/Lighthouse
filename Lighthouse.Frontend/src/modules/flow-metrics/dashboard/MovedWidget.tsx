import type { WidgetKey } from "../../../pages/Common/MetricsView/categoryMetadata";
import WidgetShell, {
	type WidgetShellProps,
} from "../../../pages/Common/MetricsView/WidgetShell";
import {
	combineWidgetStatuses,
	type WidgetStatus,
} from "../../../pages/Common/MetricsView/widgetStatus";
import type { ChartUnit } from "../charts/chartUnit";
import type { DayRange } from "../reads/metricRead";
import {
	type MovedWidgetDefinition,
	type MovedWidgetExtras,
	movedWidgets,
} from "./movedWidgets";

type MovedWidgetProps = {
	readonly widgetKey: WidgetKey;
	readonly unit: ChartUnit;
	readonly range: DayRange;
	/** Whether the reader has chosen a range that is not asked for yet, so what is on screen is on its way out. */
	readonly isCommitPending: boolean;
	readonly showTips: boolean;
	readonly info: WidgetShellProps["info"];
	readonly extras?: MovedWidgetExtras;
	/** How far the answers the tab gets for the chart have come. */
	readonly tabState?: { status: WidgetStatus; hasContentToDim: boolean };
};

/** A widget of the Metrics tab that asks for its own data. */
export const MovedWidget = ({
	widgetKey,
	unit,
	range,
	isCommitPending,
	showTips,
	info,
	extras,
	tabState = { status: "ready", hasContentToDim: true },
}: MovedWidgetProps) => {
	// Every chart takes what it needs of the extras and leaves the rest.
	const useChart: MovedWidgetDefinition["useChart"] =
		movedWidgets[widgetKey].useChart;
	const { body, status, ...chart } = useChart(unit, range, {
		...extras,
		isCommitPending,
	});
	return (
		<WidgetShell
			widgetKey={widgetKey}
			showTips={showTips}
			info={info}
			{...chart}
			hasContentToDim={chart.hasContentToDim && tabState.hasContentToDim}
			status={
				isCommitPending
					? "loading"
					: combineWidgetStatuses([status, tabState.status])
			}
		>
			{/* A chart is not drawn before what the tab gets for it has been there once. */}
			{tabState.hasContentToDim ? body : null}
		</WidgetShell>
	);
};
