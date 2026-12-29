import type { ReactNode } from "react";
import type { TrendPayload } from "../../../pages/Common/MetricsView/trendTypes";
import type {
	ViewDataPayload,
	WidgetFooter,
} from "../../../pages/Common/MetricsView/WidgetShell";
import type { WidgetStatus } from "../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../reads/metricRead";
import type { UnitKey } from "./chartUnit";

/** What a chart hands to the frame around it, wherever that frame stands. */
export type ChartView = {
	readonly status: WidgetStatus;
	readonly hasContentToDim: boolean;
	/** Null until there is something to draw. */
	readonly body: ReactNode;
	/** Whether the body is only a sentence, without the title of the chart. */
	readonly isUntitled?: boolean;
	readonly header?: WidgetFooter;
	readonly trend?: TrendPayload;
	readonly viewData?: ViewDataPayload;
};

/** All a chart needs where no Metrics tab is around it. */
export type StandAloneChartProps = {
	readonly unit: UnitKey;
	readonly range: DayRange;
};
