import type { PrintLoadState } from "./printLoadState";

/** Where the read of the report's notes stands. */
export interface PrintNotesRead {
	/** Whether the report prints its notes; when it does not, nothing else here counts. */
	readonly wanted: boolean;
	/** When the notes in hand arrived, or null when there are none. */
	readonly fetchedAt: number | null;
	readonly error: unknown;
	readonly fetching: boolean;
}

/** A section that loads something of its own, by the name the reader knows it by. */
export interface PrintSection {
	readonly title: string;
	readonly state: PrintLoadState;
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
	/** One for each section of the report that loads something of its own, in the report's order; none for a report whose answer holds it all. */
	readonly sections: readonly PrintSection[];
	/** Whether the time a hidden frame allows has run out; the print page opened by its address has no such limit. */
	readonly timedOut?: boolean;
}
