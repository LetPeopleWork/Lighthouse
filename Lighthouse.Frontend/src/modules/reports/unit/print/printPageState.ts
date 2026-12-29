import { isAFinalReadRefusal } from "../reportReadFailures";
import type { PrintPageInputs } from "./printPageInputs";

/**
 * What the print page shows, decided from what it has: still preparing; the report could not be read, with a way to
 * try again; the report was read but part of the page was not, with a way to try again; a failure nothing can mend;
 * or ready to print.
 */
export type PrintPageState =
	"preparing" | "failedRetryable" | "failedPart" | "failedFinal" | "ready";

/** Whether an answer in hand, the report or its notes, arrived after the page opened; only such an answer is ever printed. */
export const isAFreshAnswer = (
	fetchedAt: number | null,
	mountedAt: number,
): boolean => fetchedAt !== null && fetchedAt >= mountedAt;

const isAnError = (error: unknown): boolean =>
	error !== null && error !== undefined;

/** What one read alone decides, or nothing when it has not failed. */
const failedReadStateOf = (
	error: unknown,
	fetching: boolean,
	timedOut: boolean,
): PrintPageState | undefined => {
	if (isAFinalReadRefusal(error)) return "failedFinal";
	if (!isAnError(error)) return undefined;
	return fetching && !timedOut ? "preparing" : "failedRetryable";
};

const notesAreIn = ({ notes, mountedAt }: PrintPageInputs): boolean =>
	!notes.wanted || isAFreshAnswer(notes.fetchedAt, mountedAt);

/**
 * What the notes alone decide, or nothing when they are not printed or did not fail. A report without the notes it
 * should print is a report that could not be loaded, also when only time ran out.
 */
const notesStateOf = (inputs: PrintPageInputs): PrintPageState | undefined => {
	const { notes, timedOut = false } = inputs;
	if (!notes.wanted) return undefined;
	return (
		failedReadStateOf(notes.error, notes.fetching, timedOut) ??
		(timedOut && !notesAreIn(inputs) ? "failedRetryable" : undefined)
	);
};

/** A page still preparing when time runs out failed on the report when no fresh answer came, else on a part of it. */
const whenTimeRanOut = (inputs: PrintPageInputs): PrintPageState =>
	isAFreshAnswer(inputs.fetchedAt, inputs.mountedAt)
		? "failedPart"
		: "failedRetryable";

export const printPageStateOf = (inputs: PrintPageInputs): PrintPageState => {
	const decidedByAFailedRead =
		failedReadStateOf(
			inputs.reportError,
			inputs.reportFetching === true,
			inputs.timedOut === true,
		) ?? notesStateOf(inputs);
	if (decidedByAFailedRead !== undefined) return decidedByAFailedRead;
	if (
		isAnError(inputs.ownerError) ||
		isAnError(inputs.termsError) ||
		inputs.fonts === "failed" ||
		inputs.mark === "failed"
	)
		return "failedPart";

	const everythingIsIn =
		isAFreshAnswer(inputs.fetchedAt, inputs.mountedAt) &&
		notesAreIn(inputs) &&
		inputs.ownerName !== null &&
		!inputs.termsLoading &&
		inputs.fonts === "loaded" &&
		inputs.mark === "loaded";
	if (everythingIsIn) return "ready";
	return inputs.timedOut === true ? whenTimeRanOut(inputs) : "preparing";
};
