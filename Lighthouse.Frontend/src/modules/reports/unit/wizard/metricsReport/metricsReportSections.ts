import { chartLabelOf } from "../../metricsReport/chartLabel";
import { chartNamed } from "../../metricsReport/reportCharts";
import type {
	ReportTypeSections,
	SectionsContext,
} from "../sections/reportTypeSections";
import {
	isAsStored,
	type MetricsReportDraft,
	nameOf,
	withChart,
	withoutSection,
	withSectionMoved,
} from "./metricsReportDraft";

/** The charts the server has for the unit, but for any only a later version can draw. */
const offeredChartsOf = ({ templates }: SectionsContext) =>
	(
		templates.templates.find(({ templateKey }) => templateKey === "metrics")
			?.charts ?? []
	).flatMap(({ key }) => {
		const chart = chartNamed(key);
		return chart === undefined ? [] : [{ key, chart }];
	});

/** The charts of the Metrics tab as the sections of a report, each as often as it is picked; a removed one is gone. */
export const metricsReportSections: ReportTypeSections<MetricsReportDraft> = {
	mayRepeat: true,
	offered: (_, context) =>
		offeredChartsOf(context).map(({ key, chart }) => ({
			key,
			...chartLabelOf(chart, context),
		})),
	inReport: ({ sections }, context) =>
		sections.flatMap(({ id, chart: key }) => {
			const chart = chartNamed(key);
			return chart === undefined
				? []
				: [{ id, key, name: chartLabelOf(chart, context).name }];
		}),
	add: (draft, _, key) => withChart(draft, key),
	remove: (draft, _, id) => withoutSection(draft, id),
	move: (draft, _, id, direction) => withSectionMoved(draft, id, direction),
	// A report whose every chart is of a later version can still be renamed.
	mayListNone: isAsStored,
	nameOf,
	withName: (draft, name) => ({ ...draft, name }),
};
