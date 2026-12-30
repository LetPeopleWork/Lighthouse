import type {
	IReportOwner,
	IReportTemplates,
	ReportNotesInPdf,
} from "../../models/Report";
import type { ItemWordsOfUnit } from "./itemWordsOfUnit";

export interface ReportTypeStepProps<TDraft> {
	/** Missing while the units are not picked yet. */
	owner?: IReportOwner;
	templates: IReportTemplates;
	draft: TDraft;
	onChange: (draft: TDraft) => void;
	/** Whether the PDF prints the notes; every report has the choice, so it is no part of the type's draft. */
	notesInPdf: ReportNotesInPdf;
	onNotesInPdfChange: (choice: ReportNotesInPdf) => void;
	disabled: boolean;
	/** Shown as the report was created and never changed, because the report is being edited. */
	frozen?: boolean;
	/** The window lengths offered with one click, when they are not the owner's own. */
	windowPresets?: readonly number[];
	/** One window chosen for several owners: Then offers Custom. */
	forSeveralOwners?: boolean;
	/** The name of the unit the report is for, when the wizard was opened on one. */
	ownerName?: string;
	/** What the charts of that unit call its items; missing when the report is for several units. */
	itemWords?: ItemWordsOfUnit;
}
