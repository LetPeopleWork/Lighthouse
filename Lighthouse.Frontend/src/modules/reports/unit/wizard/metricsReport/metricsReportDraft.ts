import type { INewMetricsReport } from "../../../models/Report";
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

export const withSectionMoved = (
	draft: MetricsReportDraft,
	id: string,
	direction: "up" | "down",
): MetricsReportDraft => {
	const order = moved(
		draft.sections.map((section) => section.id),
		id,
		direction,
	);
	return {
		...draft,
		sections: order.flatMap((next) =>
			draft.sections.filter((section) => section.id === next),
		),
	};
};

/** The report as the server is asked to create it; only called once every step is complete. */
export const newReportOf = (
	draft: MetricsReportDraft,
): WithoutNotesInPdf<INewMetricsReport> => ({
	templateKey: "metrics",
	name: nameOf(draft),
	shownMetricKeys: [],
	metrics: {
		daysBack: daysBackOf(draft.daysBack) ?? 0,
		sections: draft.sections.map(({ chart }) => ({ chart })),
	},
});
