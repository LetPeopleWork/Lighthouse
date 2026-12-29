import type {
	IMetricsReportChange,
	IMetricsReportContent,
} from "../../../models/metricsReport";
import type {
	IMetricsReport,
	IMetricsReportEdit,
	INewMetricsReport,
	WithoutToken,
} from "../../../models/Report";
import { chartNamed } from "../../metricsReport/reportCharts";
import type { WithoutNotesInPdf } from "../notesInPdf";
import { newSectionId } from "../sections/newSectionId";
import { moved } from "../sections/sectionOrder";
import { daysBackOf, daysInWords } from "./daysBack";

/** A chart picked for the report, by the name the server knows it by; the id tells two of the same chart apart. */
interface PickedChart {
	readonly id: string;
	readonly chart: string;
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
): MetricsReportDraft => ({
	...draft,
	sections: [
		...draft.sections,
		{ id: newSectionId(draft.sections.map(({ id }) => id)), chart },
	],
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
		sections: draft.sections.map(({ chart }) => ({ chart })),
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
	const storedIds = stored?.sections.map(({ id }) => id) ?? [];
	const isUnchanged =
		sections.length === storedIds.length &&
		sections.every(({ id }, place) => id === storedIds[place]);
	return isUnchanged
		? {}
		: {
				sections: sections.map(({ id, chart }) =>
					storedIds.includes(id) ? { id, chart } : { chart },
				),
			};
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
