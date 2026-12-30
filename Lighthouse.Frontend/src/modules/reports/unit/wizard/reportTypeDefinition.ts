import type {
	IReportTemplates,
	NewReport,
	ReportChange,
} from "../../models/Report";
import type { OwnerLimitOf } from "../../models/ReportsAcrossOwners";
import type { WithoutNotesInPdf } from "./notesInPdf";
import type { ReportTypeStep } from "./reportTypeStep";
import type { SectionsContext } from "./sections/reportTypeSections";

/** A ready-made draft a user can start a new report from. */
export interface ReportStart<TDraft> {
	key: string;
	name: string;
	draft: (context: SectionsContext) => TDraft;
}

/** A type of report: how the first step offers it, and the steps it adds after that one. */
export interface ReportTypeDefinition<TDraft, TReport> {
	title: string;
	purpose: string;
	newDraft: () => TDraft;
	steps: readonly ReportTypeStep<TDraft>[];
	toNewReport: (
		draft: TDraft,
		templates: IReportTemplates,
	) => WithoutNotesInPdf<NewReport>;
	/** How a report of the type is changed. */
	edit: {
		draftOf: (report: TReport) => TDraft;
		toChange: (
			draft: TDraft,
			templates: IReportTemplates,
		) => WithoutNotesInPdf<ReportChange>;
	};
	/** Missing for a type that offers nothing to start from. */
	starts?: readonly ReportStart<TDraft>[];
	/** Whether a report of the type can be made into a PDF. */
	exportable: boolean;
	/** The length a refusal of the window names, or null while none is entered; missing for a type without such a window. */
	windowLengthOf?: (draft: TDraft) => number | null;
	/**
	 * What the type configures before any owner is picked, when one report is created for several owners; missing for a
	 * type that is for one unit only.
	 */
	forOwners?: {
		newDraft: () => TDraft;
		/** Missing for a type whose window steps offer none. */
		windowPresets?: readonly number[];
		/** Which units cannot hold what was entered; missing for a type every unit holds. */
		limitOf?: (draft: TDraft, templates: IReportTemplates) => OwnerLimitOf;
		toNewReport: (
			draft: TDraft,
			templates: IReportTemplates,
		) => WithoutNotesInPdf<NewReport>;
	};
}
