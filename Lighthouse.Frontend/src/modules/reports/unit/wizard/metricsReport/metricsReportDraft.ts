import type {
	IMetricsReportChange,
	IMetricsReportContent,
	ISentMetricsReportSection,
} from "../../../models/metricsReport";
import type {
	IMetricsReport,
	IMetricsReportEdit,
	INewMetricsReport,
	WithoutToken,
} from "../../../models/Report";
import type { ListSettings } from "../../metricsReport/itemList";
import type { StoredChartSettings } from "../../metricsReport/reportChartSettings";
import { chartNamed } from "../../metricsReport/reportCharts";
import type { WithoutNotesInPdf } from "../notesInPdf";
import { newSectionId } from "../sections/newSectionId";
import { moved } from "../sections/sectionOrder";
import { daysBackOf, daysInWords } from "./daysBack";

/** A chart picked for the report, by the name the server knows it by; the id tells two of the same chart apart. */
interface PickedChart {
	readonly id: string;
	readonly chart: string;
	readonly title?: string | null;
	readonly settings?: StoredChartSettings | null;
	readonly showChart?: boolean;
	readonly list?: ListSettings | null;
}

/** What the user has entered so far; a null name still follows the days. */
export interface MetricsReportDraft {
	readonly daysBack: string;
	readonly name: string | null;
	readonly sections: readonly PickedChart[];
	/** What a report being changed held when it was read; missing for a new one. */
	readonly stored?: Pick<IMetricsReportContent, "daysBack" | "sections">;
}

export const newMetricsReportDraft = (): MetricsReportDraft => ({
	daysBack: "90",
	name: null,
	sections: [],
});

const nameAfterTheDays = (text: string): string => {
	const daysBack = daysBackOf(text);
	return daysBack === null
		? "Metrics"
		: `Metrics, last ${daysInWords(daysBack)}`;
};

export const nameOf = ({ name, daysBack }: MetricsReportDraft): string =>
	name ?? nameAfterTheDays(daysBack);

export const withChart = (
	draft: MetricsReportDraft,
	chart: string,
	content: SectionContent = {},
): MetricsReportDraft => ({
	...draft,
	sections: [
		...draft.sections,
		{
			id: newSectionId(draft.sections.map(({ id }) => id)),
			chart,
			...content,
		},
	],
});

/** The draft with a title or other settings on one section. */
export const withSection = (
	draft: MetricsReportDraft,
	id: string,
	change: Partial<Omit<PickedChart, "id" | "chart">>,
): MetricsReportDraft => ({
	...draft,
	sections: draft.sections.map((section) =>
		section.id === id ? { ...section, ...change } : section,
	),
});

export const withoutSection = (
	draft: MetricsReportDraft,
	id: string,
): MetricsReportDraft => ({
	...draft,
	sections: draft.sections.filter((section) => section.id !== id),
});

/** Swaps the chart with the next one the user sees; one only a later version can draw keeps its place. */
export const withSectionMoved = (
	draft: MetricsReportDraft,
	id: string,
	direction: "up" | "down",
): MetricsReportDraft => {
	const seen = draft.sections.filter(
		({ chart }) => chartNamed(chart) !== undefined,
	);
	const order = moved(
		seen.map((section) => section.id),
		id,
		direction,
	);
	const inNewOrder = order.flatMap((next) =>
		seen.filter((section) => section.id === next),
	);
	return {
		...draft,
		sections: draft.sections.map(
			(section) => inNewOrder[seen.indexOf(section)] ?? section,
		),
	};
};

const setMembersOf = (
	settings: StoredChartSettings | null | undefined,
): StoredChartSettings =>
	Object.fromEntries(
		Object.entries(settings ?? {}).filter(([, value]) => value != null),
	);

const comparable = (settings: StoredChartSettings | null | undefined) =>
	JSON.stringify(
		Object.entries(setMembersOf(settings))
			.sort(([one], [other]) => one.localeCompare(other))
			.map(([member, value]) => [
				member,
				Array.isArray(value)
					? value.map(String).sort((one, other) => one.localeCompare(other))
					: value,
			]),
	);

type SectionContent = Omit<PickedChart, "id" | "chart">;

const listAsStored = (list: ListSettings | null | undefined) =>
	JSON.stringify(
		list
			? [list.columns, list.orderBy, list.descending, list.first ?? null]
			: null,
	);

/** What to send of a section: only what differs from what the server holds, which keeps the rest. */
const changedOf = (
	{ title, settings, showChart, list }: PickedChart,
	stored?: SectionContent,
): Omit<ISentMetricsReportSection, "id" | "chart"> => ({
	...((title ?? "") !== (stored?.title ?? "") && { title: title ?? "" }),
	...(comparable(settings) !== comparable(stored?.settings) && {
		settings: setMembersOf(settings),
	}),
	...((showChart ?? true) !== (stored?.showChart ?? true) && {
		showChart: showChart ?? true,
	}),
	...(listAsStored(list) !== listAsStored(stored?.list) && {
		list: list ?? null,
	}),
});

// Every step is complete by the time something is sent, so the days are a number the server takes.
const daysSentOf = ({ daysBack }: MetricsReportDraft): number =>
	daysBackOf(daysBack) ?? 0;

/** The report as the server is asked to create it; only called once every step is complete. */
export const newReportOf = (
	draft: MetricsReportDraft,
): WithoutNotesInPdf<INewMetricsReport> => ({
	templateKey: "metrics",
	name: nameOf(draft),
	shownMetricKeys: [],
	metrics: {
		daysBack: daysSentOf(draft),
		sections: draft.sections.map((section) => ({
			chart: section.chart,
			...changedOf(section),
		})),
	},
});

/** The report as it was read, its name entered, so it no longer follows the days. */
export const metricsReportDraftOf = ({
	name,
	metrics,
}: IMetricsReport): MetricsReportDraft => ({
	daysBack: String(metrics.daysBack),
	name,
	sections: metrics.sections,
	stored: metrics,
});

const changedDaysOf = (draft: MetricsReportDraft): IMetricsReportChange => {
	const daysBack = daysSentOf(draft);
	return daysBack === draft.stored?.daysBack ? {} : { daysBack };
};

const changedSectionsOf = ({
	sections,
	stored,
}: MetricsReportDraft): IMetricsReportChange => {
	const storedSections = stored?.sections ?? [];
	const sent = sections.map((section) => {
		const before = storedSections.find(({ id }) => id === section.id);
		const changed = changedOf(section, before);
		return before
			? { id: section.id, chart: section.chart, ...changed }
			: { chart: section.chart, ...changed };
	});
	const isUnchanged =
		sections.length === storedSections.length &&
		sections.every(({ id }, place) => id === storedSections[place].id) &&
		sections.every(
			(section, place) =>
				Object.keys(changedOf(section, storedSections[place])).length === 0,
		);
	return isUnchanged ? {} : { sections: sent };
};

const changedContentOf = (draft: MetricsReportDraft): IMetricsReportChange => ({
	...changedDaysOf(draft),
	...changedSectionsOf(draft),
});

/** Whether the days and the charts are those of the stored report, also when they were changed and changed back. */
export const isAsStored = (draft: MetricsReportDraft): boolean =>
	Object.keys(changedContentOf(draft)).length === 0;

/** What saving an edit changes; only called once every step is complete. */
export const reportChangeOf = (
	draft: MetricsReportDraft,
): WithoutNotesInPdf<WithoutToken<IMetricsReportEdit>> => ({
	name: nameOf(draft),
	shownMetricKeys: [],
	...(!isAsStored(draft) && { metrics: changedContentOf(draft) }),
});
