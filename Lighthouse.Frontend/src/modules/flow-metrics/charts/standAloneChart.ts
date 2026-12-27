import type { ReactNode } from "react";
import type { TrendPayload } from "../../../pages/Common/MetricsView/trendTypes";
import type { WidgetShellProps } from "../../../pages/Common/MetricsView/WidgetShell";
import type { WidgetStatus } from "../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../reads/metricRead";
import type { UnitKey } from "./chartUnit";

/** What a chart hands to the frame around it, wherever that frame stands. */
export type ChartView = {
	readonly status: WidgetStatus;
	readonly hasContentToDim: boolean;
	/** Null until there is something to draw. */
	readonly body: ReactNode;
	readonly header?: WidgetShellProps["header"];
	readonly trend?: TrendPayload;
	readonly viewData?: WidgetShellProps["viewData"];
};

/** All a chart needs where no Metrics tab is around it. */
export type StandAloneChartProps = {
	readonly unit: UnitKey;
	readonly range: DayRange;
};
