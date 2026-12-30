import { ApiError } from "../../../../services/Api/ApiError";
import type { IReportTemplates } from "../../models/Report";
import type { RefusalWords } from "./refusalWords";
import {
	COULD_NOT_SAVE,
	NO_LONGER_EXISTS,
	refusalCopyFor,
} from "./reportRefusalCopy";
import type { ReportTypeStep } from "./reportTypeStep";

export const STALE_SAVE =
	"This report was changed by someone else. Reload to see their changes.";
export const TYPE_STEP = 0;
/** An edit opens on Sections, the step with the name and most of what can be changed; the others are a step back. */
const FIRST_EDITABLE_STEP = 2;

/** Ready-made drafts stand on the first step after Type, for a new report only. */
export const startsOfferedAt = <TStart>(
	starts: readonly TStart[],
	activeStep: number,
	isEditing: boolean,
): readonly TStart[] =>
	!isEditing && activeStep === TYPE_STEP + 1 ? starts : [];

export const firstStepOf = (isEditing: boolean): number =>
	isEditing ? FIRST_EDITABLE_STEP : TYPE_STEP;

/** Somebody else saved the report after this edit read it, so the edit would overwrite theirs. */
export const isStaleSave = (error: unknown): boolean =>
	error instanceof ApiError && error.code === 409;

export const isThenBeforeCutoff = (error: unknown): boolean =>
	error instanceof ApiError && error.problemCode === "then-before-cutoff";

/** Somebody else deleted the report after this edit read it. */
export const isGone = (error: unknown): boolean =>
	error instanceof ApiError && error.code === 404;

export const saveFailureCopyFor = (
	error: unknown,
	words: RefusalWords,
): string => {
	if (isStaleSave(error)) return STALE_SAVE;
	if (isGone(error)) return NO_LONGER_EXISTS;
	return refusalCopyFor(error, words, COULD_NOT_SAVE);
};

export const canMoveOn = <TDraft>(
	step: ReportTypeStep<TDraft> | undefined,
	isFrozen: boolean,
	draft: TDraft,
	templates: IReportTemplates | undefined,
): boolean =>
	templates !== undefined &&
	(step === undefined || isFrozen || step.isComplete(draft, templates));
