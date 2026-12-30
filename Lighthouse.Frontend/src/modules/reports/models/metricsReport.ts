import type { ListSettings } from "../unit/metricsReport/itemList";
import type { StoredChartSettings } from "../unit/metricsReport/reportChartSettings";

/** A chart of a metrics report. The same chart can be there twice, so a section has an id of its own. */
interface IMetricsReportSection {
	id: string;
	/** The chart as the server names it; a later version may know one this version does not. */
	chart: string;
	/** A title of the user's own; without one the chart's name stands. */
	title?: string | null;
	settings?: StoredChartSettings | null;
	/** Missing for a section stored before a chart could be left out. */
	showChart?: boolean;
	list?: ListSettings | null;
}

/** A section as it is sent: a title or settings left out stay as they are stored. */
export interface ISentMetricsReportSection {
	id?: string;
	chart: string;
	title?: string;
	settings?: StoredChartSettings;
	showChart?: boolean;
	/** Null takes the list away; left out, it stays as it is stored. */
	list?: ListSettings | null;
}

/** What an edit changes of it; a member left out stays as it is stored. */
export interface IMetricsReportChange {
	daysBack?: number;
	/** Every section from then on, in this order; one that is not stored yet has no id. */
	sections?: ISentMetricsReportSection[];
}

/** What a metrics report shows: which days, up to the server's today, and which charts, in this order. It holds no number. */
export interface IMetricsReportContent {
	daysBack: number;
	/** The first and the last day, both included, as yyyy-MM-dd. */
	from: string;
	to: string;
	sections: IMetricsReportSection[];
}
