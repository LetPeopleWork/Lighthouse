import { createElement, type ReactElement } from "react";
import type {
	IReport,
	IReportTemplates,
	NewReport,
	ReportChange,
} from "../../models/Report";
import type { WithoutNotesInPdf } from "./notesInPdf";
import type { ReportTypeDefinition } from "./reportTypeDefinition";
import type { ReportTypeStep } from "./reportTypeStep";
import type { ReportTypeStepProps } from "./reportTypeStepProps";
import {
	definitionOf,
	type ReportTypeOfWizard,
	reportTypes,
} from "./reportTypes";
import { canMoveOn } from "./reportWizardRules";

type StepContentProps = Omit<
	ReportTypeStepProps<unknown>,
	"draft" | "onChange"
> & { onChange: (report: ReportInTheMaking) => void };

/** One of the steps the type adds, as far as it is filled in. */
interface StepInTheMaking {
	readonly frozenOnEdit: boolean;
	readonly canMoveOn: (
		isFrozen: boolean,
		templates: IReportTemplates | undefined,
	) => boolean;
	readonly contentWith: (props: StepContentProps) => ReactElement;
}

/** What is entered for a report together with its type, so a type is never handed what was entered for another. */
export interface ReportInTheMaking {
	readonly type: ReportTypeOfWizard;
	readonly title: string;
	readonly stepLabels: readonly string[];
	readonly windowLengthDays: number | null;
	readonly stepAt: (position: number) => StepInTheMaking | undefined;
	readonly toNewReport: (
		templates: IReportTemplates,
	) => WithoutNotesInPdf<NewReport>;
	/** Missing for a type whose reports cannot be changed. */
	readonly toChange?: (
		templates: IReportTemplates,
	) => WithoutNotesInPdf<ReportChange>;
}

const changeOf = <TDraft>(
	{ edit }: ReportTypeDefinition<TDraft>,
	draft: TDraft,
): ReportInTheMaking["toChange"] =>
	edit && ((templates) => edit.toChange(draft, templates));

const withDraft = <TDraft>(
	type: ReportTypeOfWizard,
	definition: ReportTypeDefinition<TDraft>,
	draft: TDraft,
): ReportInTheMaking => ({
	type,
	title: definition.title,
	stepLabels: definition.steps.map(({ label }) => label),
	windowLengthDays: definition.windowLengthOf?.(draft) ?? null,
	toNewReport: (templates) => definition.toNewReport(draft, templates),
	toChange: changeOf(definition, draft),
	stepAt: (position) => {
		const step: ReportTypeStep<TDraft> | undefined = definition.steps[position];
		return (
			step && {
				frozenOnEdit: step.frozenOnEdit === true,
				canMoveOn: (isFrozen, templates) =>
					canMoveOn(step, isFrozen, draft, templates),
				contentWith: ({ onChange, ...props }) =>
					createElement(step.component, {
						...props,
						draft,
						onChange: (next: TDraft) =>
							onChange(withDraft(type, definition, next)),
					}),
			}
		);
	},
});

/** A new report of the type, with nothing entered yet. */
export const newReportInTheMaking = <K extends ReportTypeOfWizard>(
	type: K,
): ReportInTheMaking => {
	const definition = definitionOf(type);
	return withDraft(type, definition, definition.newDraft());
};

/** A report that was created before, as it stands. */
export const reportBeingChanged = (report: IReport): ReportInTheMaking => {
	const definition = reportTypes["then-and-now"];
	return withDraft("then-and-now", definition, definition.edit.draftOf(report));
};
