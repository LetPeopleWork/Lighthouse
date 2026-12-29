import type {
	IReport,
	IReportSection,
	IReportTemplateMetric,
	IReportTemplates,
	ReportMetricKey,
} from "../../../models/Report";
import { panelFor } from "../../panels/reportPanelRegistry";

/** What the user chose for the sections so far; a null field still follows what the report or the server starts with. */
export interface SectionsDraft {
	shownMetricKeys: ReportMetricKey[] | null;
	/** Every section, once the user changed what one shows; null until then, and then not sent. */
	sections: IReportSection[] | null;
	/** The sections of a report being edited as it was read; a new report starts with the server's own. */
	readSections?: IReportSection[];
	/** The metrics a report being edited captured when it was created; a new report captures every one offered. */
	capturedMetricKeys?: ReportMetricKey[];
}

/** The sections of a report as it was read, none of them changed yet. */
export const sectionsDraftOf = (report: IReport): SectionsDraft => ({
	shownMetricKeys: [...report.shownMetricKeys],
	sections: null,
	readSections: report.sections,
	capturedMetricKeys: (
		Object.keys(report.thenAndNow.metrics) as ReportMetricKey[]
	).filter((key) => (report.thenAndNow.metrics[key] ?? null) !== null),
});

export const isCaptured = (
	draft: SectionsDraft,
	key: ReportMetricKey,
): boolean =>
	draft.capturedMetricKeys === undefined ||
	draft.capturedMetricKeys.includes(key);

/** The metrics the server offers for Then & Now, also those this version has no panel for. */
export const templateMetricsOf = (
	templates: IReportTemplates,
): readonly IReportTemplateMetric[] =>
	templates.templates.find(
		(template) => template.templateKey === "then-and-now",
	)?.metrics ?? [];

/** The metrics the server offers for Then & Now that this version has a panel to show. */
export const offeredMetricsOf = (
	templates: IReportTemplates,
): ReportMetricKey[] =>
	templateMetricsOf(templates)
		.map((metric) => metric.key)
		.filter((key) => panelFor(key) !== undefined);

export const shownMetricsOf = (
	draft: SectionsDraft,
	templates: IReportTemplates,
): ReportMetricKey[] => draft.shownMetricKeys ?? offeredMetricsOf(templates);

/** The sections as they stand: changed by the user, read with the report, or those the server starts a new one with. */
export const sectionsOf = (
	draft: SectionsDraft,
	templates: IReportTemplates,
): readonly IReportSection[] =>
	draft.sections ??
	draft.readSections ??
	templateMetricsOf(templates).map(({ key, numbers, startingNumbers }) => ({
		id: key,
		metricSettings:
			numbers.length === 0 ? null : { numbers: [...startingNumbers] },
	}));

/** Nothing for sections nobody changed, so the server keeps its own. */
export const changedSectionsOf = ({
	sections,
}: SectionsDraft): { sections?: IReportSection[] } =>
	sections === null ? {} : { sections };
