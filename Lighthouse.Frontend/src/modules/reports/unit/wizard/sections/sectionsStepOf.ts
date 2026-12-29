import type { ReportTypeStep } from "../reportTypeStep";
import type { ReportTypeSections } from "./reportTypeSections";

export const sectionsStepOf = <TDraft>(
	_sections: ReportTypeSections<TDraft>,
): ReportTypeStep<TDraft> => ({
	label: "Sections",
	component: () => null,
	isComplete: () => false,
});
