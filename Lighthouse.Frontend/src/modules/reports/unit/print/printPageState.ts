import { isAFinalReadRefusal } from "../reportReadFailures";

/**
 * What the print page shows, decided from what it has: still preparing; the report could not be read, with a way to
 * try again; the report was read but part of the page was not, with a way to try again; a failure nothing can mend;
 * or ready to print.
 */
export type PrintPageState =
	"preparing" | "failedRetryable" | "failedPart" | "failedFinal" | "ready";

/** Where something the page asks the browser to load stands: still being asked for, in, or it could not be loaded. */
export type PrintLoadState = "pending" | "loaded" | "failed";

/** Where the read of the report's notes stands. */
export interface PrintNotesRead {
	/** Whether the report prints its notes; when it does not, nothing else here counts. */
	readonly wanted: boolean;
	/** When the notes in hand arrived, or null when there are none. */
	readonly fetchedAt: number | null;
	readonly error: unknown;
	readonly fetching: boolean;
}

/** Everything the print page's state depends on, and nothing else. */
export interface PrintPageInputs {
	/** When the report answer in hand arrived, or null when there is none. */
	readonly fetchedAt: number | null;
	/** When the print page was opened; an answer from before it is held but never printed. */
	readonly mountedAt: number;
	readonly reportError: unknown;
	/** Whether the report is being read at this moment, as Retry does; a failure that read may mend is not shown meanwhile. */
	readonly reportFetching?: boolean;
	readonly notes: PrintNotesRead;
	readonly ownerName: string | null;
	readonly ownerError: unknown;
	readonly termsLoading: boolean;
	readonly termsError: unknown;
	readonly fonts: PrintLoadState;
	/** The Lighthouse mark in the footer, a picture the browser fetches. */
	readonly mark: PrintLoadState;
	/** Whether the time a hidden frame allows has run out; the print page opened by its address has no such limit. */
	readonly timedOut?: boolean;
}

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
