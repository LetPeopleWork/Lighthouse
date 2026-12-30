import { createElement, type ReactElement } from "react";
import type {
	IReportTemplates,
	NewReport,
	OpenedReport,
	ReportChange,
} from "../../models/Report";
import type { OwnerLimitOf } from "../../models/ReportsAcrossOwners";
import type { WithoutNotesInPdf } from "./notesInPdf";
import type { ReportTypeDefinition } from "./reportTypeDefinition";
import type { ReportTypeStep } from "./reportTypeStep";
import type { ReportTypeStepProps } from "./reportTypeStepProps";
import {
	definitionOf,
	type ReportByType,
	type ReportTypeOfWizard,
} from "./reportTypes";
import { canMoveOn } from "./reportWizardRules";
import type { SectionsContext } from "./sections/reportTypeSections";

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
	/** Which units cannot hold what was entered, when the report is for several. */
	readonly limitOf: (templates: IReportTemplates) => OwnerLimitOf;
	/** The ready-made drafts of the type, and the one last chosen. */
	readonly starts: readonly { readonly key: string; readonly name: string }[];
	readonly startedFrom: string | null;
	/** Replaces what was entered with the start's draft, or with an empty one. */
	readonly startFrom: (
		key: string | null,
		context: SectionsContext,
	) => ReportInTheMaking;
	readonly stepAt: (position: number) => StepInTheMaking | undefined;
	readonly toNewReport: (
		templates: IReportTemplates,
	) => WithoutNotesInPdf<NewReport>;
	readonly toChange: (
		templates: IReportTemplates,
	) => WithoutNotesInPdf<ReportChange>;
}

const everyUnitHolds: OwnerLimitOf = () => null;

const withDraft = <TDraft, TReport>(
	type: ReportTypeOfWizard,
	definition: ReportTypeDefinition<TDraft, TReport>,
	draft: TDraft,
	startedFrom: string | null = null,
): ReportInTheMaking => ({
	type,
	limitOf: (templates) =>
		definition.forOwners?.limitOf?.(draft, templates) ?? everyUnitHolds,
	starts: definition.starts ?? [],
	startedFrom,
	startFrom: (key, context) => {
		const start = definition.starts?.find((offered) => offered.key === key);
		return withDraft(
			type,
			definition,
			start?.draft(context) ?? definition.newDraft(),
			start?.key ?? null,
		);
	},
	title: definition.title,
	stepLabels: definition.steps.map(({ label }) => label),
	windowLengthDays: definition.windowLengthOf?.(draft) ?? null,
	toNewReport: (templates) => definition.toNewReport(draft, templates),
	toChange: (templates) => definition.edit.toChange(draft, templates),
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
							onChange(withDraft(type, definition, next, startedFrom)),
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

/** A report to be created for several units, which are picked after it is filled in. */
export const newReportForUnitsInTheMaking = <K extends ReportTypeOfWizard>(
	type: K,
): ReportInTheMaking => {
	const definition = definitionOf(type);
	const { newDraft, toNewReport } = definition.forOwners ?? definition;
	return withDraft(type, { ...definition, newDraft, toNewReport }, newDraft());
};

const reportOfTypeBeingChanged = <K extends ReportTypeOfWizard>(
	type: K,
	report: ReportByType[K],
): ReportInTheMaking => {
	const definition = definitionOf(type);
	return withDraft(type, definition, definition.edit.draftOf(report));
};

/** A report that was created before, as it stands. */
export const reportBeingChanged = (report: OpenedReport): ReportInTheMaking =>
	"metrics" in report
		? reportOfTypeBeingChanged("metrics", report)
		: reportOfTypeBeingChanged("then-and-now", report);
