import type {
	IReport,
	IReportSection,
	IReportTemplateMetric,
	IReportTemplates,
	ReportMetricKey,
} from "../../../models/Report";
import { numberNameOf, panelFor } from "../../panels/reportPanelRegistry";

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

const templateMetricsOf = (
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

export const withMetricTicked = <TDraft extends SectionsDraft>(
	draft: TDraft,
	templates: IReportTemplates,
	key: ReportMetricKey,
	ticked: boolean,
): TDraft => {
	const shown = shownMetricsOf(draft, templates);
	return {
		...draft,
		shownMetricKeys: ticked
			? [...shown, key]
			: shown.filter((shownKey) => shownKey !== key),
	};
};

/** The sections as they stand: changed by the user, read with the report, or those the server starts a new one with. */
const sectionsOf = (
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

/** A number a metric's section can show, as the step offers it. */
export interface OfferedNumber {
	readonly number: string;
	readonly label: string;
	readonly ticked: boolean;
}

const offeredWordsOf = (
	templates: IReportTemplates,
	key: ReportMetricKey,
): readonly string[] =>
	templateMetricsOf(templates).find((metric) => metric.key === key)?.numbers ??
	[];

const chosenWordsOf = (
	draft: SectionsDraft,
	templates: IReportTemplates,
	key: ReportMetricKey,
): readonly string[] =>
	sectionsOf(draft, templates).find(({ id }) => id === key)?.metricSettings
		?.numbers ?? [];

/** The numbers the server offers for the metric that this version has a word for; none for one shown as a whole. */
export const offeredNumbersOf = (
	draft: SectionsDraft,
	templates: IReportTemplates,
	key: ReportMetricKey,
): readonly OfferedNumber[] => {
	const chosen = chosenWordsOf(draft, templates, key);
	return offeredWordsOf(templates, key).flatMap((number) => {
		const label = numberNameOf(key, number);
		return label === undefined
			? []
			: [{ number, label, ticked: chosen.includes(number) }];
	});
};

/** The draft with one number of a metric ticked or not; from then on every section is sent, in the report's order. */
export const withNumberTicked = <TDraft extends SectionsDraft>(
	draft: TDraft,
	templates: IReportTemplates,
	key: ReportMetricKey,
	number: string,
	ticked: boolean,
): TDraft => {
	const chosen = chosenWordsOf(draft, templates, key);
	const numbers = offeredWordsOf(templates, key).filter((offered) =>
		offered === number ? ticked : chosen.includes(offered),
	);
	return {
		...draft,
		sections: sectionsOf(draft, templates).map((section) =>
			section.id === key
				? { ...section, metricSettings: { numbers } }
				: section,
		),
	};
};

/** Whether numbers are offered and none of them is ticked, which a shown metric may not have. */
export const lacksANumber = (offered: readonly OfferedNumber[]): boolean =>
	offered.length > 0 && !offered.some(({ ticked }) => ticked);

/** Whether every shown metric that offers numbers shows at least one of them. */
export const everyShownMetricHasANumber = (
	draft: SectionsDraft,
	templates: IReportTemplates,
): boolean =>
	shownMetricsOf(draft, templates).every(
		(key) => !lacksANumber(offeredNumbersOf(draft, templates, key)),
	);

/** Nothing for sections nobody changed, so the server keeps its own. */
export const changedSectionsOf = ({
	sections,
}: SectionsDraft): { sections?: IReportSection[] } =>
	sections === null ? {} : { sections };

/** The sections the step lists, in the report's order: every one this version has a panel for, shown or not. */
export const listedMetricsOf = (
	draft: SectionsDraft,
	templates: IReportTemplates,
): ReportMetricKey[] =>
	sectionsOf(draft, templates)
		.map(({ id }) => id as ReportMetricKey)
		.filter((key) => panelFor(key) !== undefined);

/** The draft with a section one listed place higher or lower; from then on every section is sent, in that order. */
export const moveSection = <TDraft extends SectionsDraft>(
	draft: TDraft,
	templates: IReportTemplates,
	key: ReportMetricKey,
	direction: "up" | "down",
): TDraft => {
	const listed = listedMetricsOf(draft, templates);
	const from = listed.indexOf(key);
	const neighbour = listed[from + (direction === "up" ? -1 : 1)];
	if (from < 0 || neighbour === undefined) return draft;

	const sections = [...sectionsOf(draft, templates)];
	const moved = sections.findIndex(({ id }) => id === key);
	const passed = sections.findIndex(({ id }) => id === neighbour);
	[sections[moved], sections[passed]] = [sections[passed], sections[moved]];
	return { ...draft, sections };
};
