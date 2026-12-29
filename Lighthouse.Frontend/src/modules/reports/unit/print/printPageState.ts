import { isAFinalReadRefusal } from "../reportReadFailures";
import type { PrintLoadState } from "./printLoadState";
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

type SectionsInTime = Pick<PrintPageInputs, "sections" | "timedOut">;

/**
 * Where all sections together stand. A failed one waits until none is on its way, so the reader hears of all of them at once;
 * when time runs out, one still on its way has failed too.
 */
const sectionsStateOf = ({
	sections,
	timedOut = false,
}: SectionsInTime): PrintLoadState => {
	if (sections.some(({ state }) => state === "pending"))
		return timedOut ? "failed" : "pending";
	return sections.some(({ state }) => state === "failed") ? "failed" : "loaded";
};

/** The titles of the sections a page fails on, in the report's order; none before all of them can be told. */
export const failedSectionsOf = (inputs: SectionsInTime): string[] =>
	sectionsStateOf(inputs) === "failed"
		? inputs.sections
				.filter(({ state }) => state !== "loaded")
				.map(({ title }) => title)
		: [];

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
	const sections = sectionsStateOf(inputs);
	if (
		isAnError(inputs.ownerError) ||
		isAnError(inputs.termsError) ||
		inputs.fonts === "failed" ||
		inputs.mark === "failed" ||
		sections === "failed"
	)
		return "failedPart";

	const everythingIsIn =
		isAFreshAnswer(inputs.fetchedAt, inputs.mountedAt) &&
		notesAreIn(inputs) &&
		inputs.ownerName !== null &&
		!inputs.termsLoading &&
		inputs.fonts === "loaded" &&
		inputs.mark === "loaded" &&
		sections === "loaded";
	if (everythingIsIn) return "ready";
	return inputs.timedOut === true ? whenTimeRanOut(inputs) : "preparing";
};
