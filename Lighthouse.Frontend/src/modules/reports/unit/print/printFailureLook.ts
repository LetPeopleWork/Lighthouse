import { finalFailureOf } from "../wizard/reportRefusalCopy";
import type { FailureLook } from "./failureLook";
import type { PrintPageState } from "./printPageState";
import {
	PART_OF_THE_PAGE_COULD_NOT_BE_LOADED,
	THE_REPORT_COULD_NOT_BE_LOADED,
} from "./usePrintOnce";

const inOneSentence = new Intl.ListFormat("en", { type: "conjunction" });

/** What a failed page says of the sections it failed on. A chart that is there twice is named once. */
export const sectionsCouldNotBeLoaded = (titles: readonly string[]): string =>
	`${inOneSentence.format(new Set(titles))} could not be loaded, so no PDF was made.`;

interface AsksAgain {
	readonly forTheReport: () => void;
	readonly forTheFailedPart: () => void;
}

/** What went wrong reading the report and its notes; the notes are asked for only once the report is in, so its error comes first. */
interface ReadErrors {
	readonly ofTheReport: unknown;
	readonly ofTheNotes: unknown;
}

/** What a failed page says, and whether Retry is offered: never for a report that asking again will not change. */
export const failureLookOf = (
	state: PrintPageState,
	errors: ReadErrors,
	askAgain: AsksAgain,
	failedSections: readonly string[],
): FailureLook => {
	switch (state) {
		case "failedRetryable":
			return {
				message: THE_REPORT_COULD_NOT_BE_LOADED,
				retry: askAgain.forTheReport,
			};
		case "failedPart":
			return {
				message:
					failedSections.length === 0
						? PART_OF_THE_PAGE_COULD_NOT_BE_LOADED
						: sectionsCouldNotBeLoaded(failedSections),
				retry: askAgain.forTheFailedPart,
			};
		case "failedFinal":
			return {
				message:
					finalFailureOf(errors.ofTheReport ?? errors.ofTheNotes) ??
					THE_REPORT_COULD_NOT_BE_LOADED,
			};
		default:
			return {};
	}
};
