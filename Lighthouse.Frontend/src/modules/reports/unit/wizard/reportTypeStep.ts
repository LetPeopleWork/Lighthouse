import type React from "react";
import type { IReportTemplates } from "../../models/Report";
import type { ReportTypeStepProps } from "./reportTypeStepProps";

export interface ReportTypeStep<TDraft> {
	label: string;
	component: React.FC<Readonly<ReportTypeStepProps<TDraft>>>;
	isComplete: (draft: TDraft, templates: IReportTemplates) => boolean;
	frozenOnEdit?: boolean;
}
