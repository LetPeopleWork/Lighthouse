import { createElement } from "react";
import type { ReportTypeStep } from "../reportTypeStep";
import type { ReportTypeStepProps } from "../reportTypeStepProps";
import type { ReportTypeSections } from "./reportTypeSections";
import SectionsStep from "./SectionsStep";

/** The step that lists the sections of a report, for a type that says what its sections are. */
export const sectionsStepOf = <TDraft>(
	sections: ReportTypeSections<TDraft>,
): ReportTypeStep<TDraft> => ({
	label: "Sections",
	component: (props: Readonly<ReportTypeStepProps<TDraft>>) =>
		createElement(SectionsStep<TDraft>, { ...props, type: sections }),
	isComplete: (draft, templates) => {
		// Whether something is missing does not depend on the instance's words, so the keys stand in for them.
		const context = { templates, getTerm: (key: string) => key };
		return (
			sections.nameOf(draft, context).trim() !== "" &&
			(sections.inReport(draft, context).length > 0 ||
				sections.mayListNone?.(draft) === true) &&
			(sections.isComplete?.(draft, context) ?? true)
		);
	},
});
