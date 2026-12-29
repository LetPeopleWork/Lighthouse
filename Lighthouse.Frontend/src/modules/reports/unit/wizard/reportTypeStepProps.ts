import type { IReportOwner, IReportTemplates } from "../../models/Report";

export interface ReportTypeStepProps<TDraft> {
	owner: IReportOwner;
	templates: IReportTemplates;
	draft: TDraft;
	onChange: (draft: TDraft) => void;
	disabled: boolean;
	/** Shown as the report was created and never changed, because the report is being edited. */
	frozen?: boolean;
	/** The window lengths offered with one click, when they are not the owner's own. */
	windowPresets?: readonly number[];
	/** One window chosen for several owners: Then offers Custom. */
	forSeveralOwners?: boolean;
	/** The name of the unit the report is for, when the wizard was opened on one. */
	ownerName?: string;
}
