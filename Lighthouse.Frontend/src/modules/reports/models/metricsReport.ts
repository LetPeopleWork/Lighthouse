/** A chart of a metrics report. The same chart can be there twice, so a section has an id of its own. */
interface IMetricsReportSection {
	id: string;
	/** The chart as the server names it; a later version may know one this version does not. */
	chart: string;
}

/** What a metrics report shows: which days, up to the server's today, and which charts, in this order. It holds no number. */
export interface IMetricsReportContent {
	daysBack: number;
	/** The first and the last day, both included, as yyyy-MM-dd. */
	from: string;
	to: string;
	sections: IMetricsReportSection[];
}
