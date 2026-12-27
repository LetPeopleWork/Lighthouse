import WidgetShell, {
	type WidgetShellProps,
} from "../../../pages/Common/MetricsView/WidgetShell";
import type { ChartUnit } from "../charts/chartUnit";
import type { DayRange } from "../reads/metricRead";
import { type MovedWidgetKey, movedWidgets } from "./movedWidgets";

type MovedWidgetProps = {
	readonly widgetKey: MovedWidgetKey;
	readonly unit: ChartUnit;
	readonly range: DayRange;
	/** Whether the reader has chosen a range that is not asked for yet, so what is on screen is on its way out. */
	readonly isCommitPending: boolean;
	readonly showTips: boolean;
	readonly info: WidgetShellProps["info"];
};

/** A widget of the Metrics tab that asks for its own data. */
export const MovedWidget = ({
	widgetKey,
	unit,
	range,
	isCommitPending,
	showTips,
	info,
}: MovedWidgetProps) => {
	const { useChart } = movedWidgets[widgetKey];
	const { body, status, ...chart } = useChart(unit, range);
	return (
		<WidgetShell
			widgetKey={widgetKey}
			showTips={showTips}
			info={info}
			{...chart}
			status={isCommitPending ? "loading" : status}
		>
			{body}
		</WidgetShell>
	);
};
