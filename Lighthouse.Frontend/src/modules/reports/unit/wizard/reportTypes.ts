import { parseLocalDate } from "../../../../utils/date/localDate";
import type {
	IMetricsReport,
	IReport,
	IReportTemplates,
	ReportOwnerRole,
} from "../../models/Report";
import type { IReportCreationOptions } from "../../models/ReportsAcrossOwners";
import { daysBackOf } from "./metricsReport/daysBack";
import {
	type MetricsReportDraft,
	reportChangeOf as metricsReportChangeOf,
	metricsReportDraftOf,
	newMetricsReportDraft,
	newReportOf as newMetricsReportOf,
} from "./metricsReport/metricsReportDraft";
import { metricsReportSections } from "./metricsReport/metricsReportSections";
import StartStep from "./metricsReport/StartStep";
import type { ReportTypeDefinition } from "./reportTypeDefinition";
import { sectionsStepOf } from "./sections/sectionsStepOf";
import ThenStep from "./thenAndNow/ThenStep";
import {
	lengthOf,
	newReportOf,
	newThenAndNowDraft,
	reportChangeOf,
	type ThenAndNowDraft,
	thenAndNowDraftOf,
	thenEndOf,
	thenRefusalOf,
} from "./thenAndNow/thenAndNowDraft";
import { thenAndNowSections } from "./thenAndNow/thenAndNowSections";

interface DraftByType {
	"then-and-now": ThenAndNowDraft;
	metrics: MetricsReportDraft;
}

/** What a report of each type is once it is opened. */
export interface ReportByType {
	"then-and-now": IReport;
	metrics: IMetricsReport;
}

/** The types the wizard has steps for. */
export type ReportTypeOfWizard = keyof DraftByType;

type DefinitionByType = {
	[K in ReportTypeOfWizard]: ReportTypeDefinition<
		DraftByType[K],
		ReportByType[K]
	>;
};

export const reportTypes = {
	"then-and-now": {
		title: "Then & Now",
		purpose: "Set today's flow against a window that stays as it was.",
		newDraft: newThenAndNowDraft,
		steps: [
			{
				label: "Then",
				component: ThenStep,
				frozenOnEdit: true,
				isComplete: (draft, templates) =>
					parseLocalDate(thenEndOf(draft, templates)) !== null &&
					lengthOf(draft.thenLength) !== null &&
					thenRefusalOf(draft, templates) === null,
			},
			sectionsStepOf(thenAndNowSections),
		],
		toNewReport: newReportOf,
		edit: { draftOf: thenAndNowDraftOf, toChange: reportChangeOf },
		exportable: true,
		windowLengthOf: (draft) => lengthOf(draft.thenLength),
		forOwners: {
			newDraft: newThenAndNowDraft,
			windowPresets: [30, 90, 180],
			toNewReport: newReportOf,
		},
	},
	metrics: {
		title: "Metrics",
		purpose: "The charts you pick, always up to date.",
		newDraft: newMetricsReportDraft,
		steps: [
			{
				label: "Start",
				component: StartStep,
				isComplete: ({ daysBack }) => daysBackOf(daysBack) !== null,
			},
			sectionsStepOf(metricsReportSections),
		],
		toNewReport: newMetricsReportOf,
		edit: { draftOf: metricsReportDraftOf, toChange: metricsReportChangeOf },
		exportable: true,
	},
} satisfies DefinitionByType;

const definitions: DefinitionByType = reportTypes;

/** A type together with what its draft is, for a caller that handles any type. */
export const definitionOf = <K extends ReportTypeOfWizard>(
	type: K,
): ReportTypeDefinition<DraftByType[K], ReportByType[K]> => definitions[type];

/** Every type, in the order the wizard offers them. */
export const allTypes = Object.keys(reportTypes) as ReportTypeOfWizard[];

/** The types a report for several units can have. */
export const typesForSeveralUnits = allTypes.filter(
	(type) => definitions[type].forOwners !== undefined,
);

/** The type a new report starts with: the first the unit may still have a report of, or the first of all. */
export const startingTypeOf = (
	fullTypes: readonly string[],
): ReportTypeOfWizard =>
	allTypes.find((type) => !fullTypes.includes(type)) ?? allTypes[0];

/**
 * What a report needs, read for several owners at once, in the shape the steps read for one owner. No owner's
 * kept history is known yet, so none bounds the windows here; every metric any kind of owner offers is offered.
 */
export const templatesForOwnersOf = (
	options: IReportCreationOptions,
	/** The levels on which the user may create a report. */
	_roles?: readonly ReportOwnerRole[],
): IReportTemplates => ({
	today: options.today,
	earliestStart: null,
	minimumLengthDays: options.minimumLengthDays,
	templates: options.templates.map(
		({ templateKey, metricKeysByRole: { leaf, upper }, metrics }) => ({
			templateKey,
			metrics: metrics.filter(
				({ key }) => leaf.includes(key) || upper.includes(key),
			),
		}),
	),
});

const knownDefinitionOf = (templateKey: string) => {
	const type = allTypes.find((known) => known === templateKey);
	return type && definitions[type];
};

/** The title of a Type as the server names it, or undefined for one this version does not know. */
export const reportTypeTitleOf = (templateKey: string): string | undefined =>
	knownDefinitionOf(templateKey)?.title;

/** Whether a report of the Type can be made into a PDF; never for one this version does not know. */
export const isExportable = (templateKey: string): boolean =>
	knownDefinitionOf(templateKey)?.exportable === true;

/** Whether a report of the Type can be changed; never for one this version does not know. */
export const isEditable = (templateKey: string): boolean =>
	knownDefinitionOf(templateKey) !== undefined;
