import { parseLocalDate } from "../../../../utils/date/localDate";
import type { IReportTemplates, ReportTemplateKey } from "../../models/Report";
import type { IReportCreationOptions } from "../../models/ReportsAcrossOwners";
import type { ReportTypeDefinition } from "./reportTypeDefinition";
import { everyShownMetricHasANumber } from "./thenAndNow/metricNumbers";
import { shownMetricsOf } from "./thenAndNow/sectionsDraft";
import ThenAndNowSectionsStep from "./thenAndNow/ThenAndNowSectionsStep";
import ThenStep from "./thenAndNow/ThenStep";
import {
	lengthOf,
	nameOf,
	newReportOf,
	newThenAndNowDraft,
	reportChangeOf,
	type ThenAndNowDraft,
	thenAndNowDraftOf,
	thenEndOf,
	thenRefusalOf,
} from "./thenAndNow/thenAndNowDraft";

interface DraftByType {
	"then-and-now": ThenAndNowDraft;
}

export const reportTypes: {
	[K in ReportTemplateKey]: ReportTypeDefinition<DraftByType[K]>;
} = {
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
			{
				label: "Sections",
				component: ThenAndNowSectionsStep,
				isComplete: (draft, templates) =>
					nameOf(draft, templates).trim() !== "" &&
					shownMetricsOf(draft, templates).length > 0 &&
					everyShownMetricHasANumber(draft, templates),
			},
		],
		toNewReport: newReportOf,
		draftOf: thenAndNowDraftOf,
		toChange: reportChangeOf,
		windowLengthOf: (draft) => lengthOf(draft.thenLength),
		forOwners: {
			newDraft: newThenAndNowDraft,
			windowPresets: [30, 90, 180],
			toNewReport: newReportOf,
		},
	},
};

/**
 * What a report needs, read for several owners at once, in the shape the steps read for one owner. No owner's
 * kept history is known yet, so none bounds the windows here; every metric any kind of owner offers is offered.
 */
export const templatesForOwnersOf = (
	options: IReportCreationOptions,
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

/** The title of a Type as the server names it, or undefined for one this version does not know. */
export const reportTypeTitleOf = (templateKey: string): string | undefined =>
	Object.keys(reportTypes).includes(templateKey)
		? reportTypes[templateKey as ReportTemplateKey].title
		: undefined;

/** Whether this version can show a report of the Type, and so edit or print it. */
export const isShownByThisVersion = (templateKey: string): boolean =>
	reportTypeTitleOf(templateKey) !== undefined;
