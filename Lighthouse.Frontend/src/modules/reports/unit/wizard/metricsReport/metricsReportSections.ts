import { useChartUnit } from "../../../../flow-metrics";
import { chartLabelOf } from "../../metricsReport/chartLabel";
import { hasRightRowCount } from "../../metricsReport/itemList";
import { chartNamed } from "../../metricsReport/reportCharts";
import { sectionNameOf } from "../../metricsReport/sectionName";
import type {
	ReportTypeSections,
	SectionsContext,
} from "../sections/reportTypeSections";
import ChartSettingsPanel from "./ChartSettingsPanel";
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

function useNamedCycleTimes({ level, id }: { level: number; id: number }) {
	const definitions = useChartUnit({ level, number: id }).unit
		?.cycleTimeDefinitions;
	return {
		namedCycleTimeName: (definitionId: number) =>
			definitions?.find((definition) => definition.id === definitionId)?.name ??
			null,
	};
}

/** The charts of the Metrics tab as the sections of a report, each as often as it is picked; a removed one is gone. */
export const metricsReportSections: ReportTypeSections<MetricsReportDraft> = {
	mayRepeat: true,
	offered: (_, context) =>
		offeredChartsOf(context).map(({ key, chart }) => ({
			key,
			...chartLabelOf(chart, context),
		})),
	inReport: ({ sections }, context) => {
		// The step always says which chart a row is, so a title of one's own is no part of its name.
		const untitled = sections.map(({ id, chart, settings }) => ({
			id,
			chart,
			settings,
		}));
		const words = {
			getTerm: context.getTerm,
			namedCycleTimeName: context.namedCycleTimeName ?? (() => null),
		};
		return sections.flatMap(({ id, chart: key, title }, place) => {
			const chart = chartNamed(key);
			return chart === undefined
				? []
				: [
						{
							id,
							key,
							title: title ?? undefined,
							name: sectionNameOf(
								undefined,
								chartLabelOf(chart, context).name,
								untitled[place],
								untitled,
								words,
							),
						},
					];
		});
	},
	Settings: ChartSettingsPanel,
	settingsOpenUnderTheRow: true,
	useUnitContext: useNamedCycleTimes,
	add: (draft, _, key) => withChart(draft, key),
	remove: (draft, _, id) => withoutSection(draft, id),
	move: (draft, _, id, direction) => withSectionMoved(draft, id, direction),
	// A report whose every chart is of a later version can still be renamed.
	mayListNone: isAsStored,
	isComplete: ({ sections }) =>
		sections.every(({ list }) => hasRightRowCount(list)),
	nameOf,
	withName: (draft, name) => ({ ...draft, name }),
};
