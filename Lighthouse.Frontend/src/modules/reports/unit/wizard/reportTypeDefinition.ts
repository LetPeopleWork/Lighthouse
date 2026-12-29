import type {
	INewReport,
	IReport,
	IReportTemplates,
	NewReport,
	ReportChange,
} from "../../models/Report";
import type { WithoutNotesInPdf } from "./notesInPdf";
import type { ReportTypeStep } from "./reportTypeStep";

/** A type of report: how the first step offers it, and the steps it adds after that one. */
export interface ReportTypeDefinition<TDraft> {
	title: string;
	purpose: string;
	newDraft: () => TDraft;
	steps: readonly ReportTypeStep<TDraft>[];
	toNewReport: (
		draft: TDraft,
		templates: IReportTemplates,
	) => WithoutNotesInPdf<NewReport>;
	/** How a report of the type is changed; missing for a type that cannot be. */
	edit?: {
		draftOf: (report: IReport) => TDraft;
		toChange: (
			draft: TDraft,
			templates: IReportTemplates,
		) => WithoutNotesInPdf<ReportChange>;
	};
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
		windowPresets: readonly number[];
		toNewReport: (
			draft: TDraft,
			templates: IReportTemplates,
		) => WithoutNotesInPdf<INewReport>;
	};
}
