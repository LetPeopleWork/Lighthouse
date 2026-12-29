import type { PrintPageState } from "./printPageState";
import type { PrintFailureLook } from "./usePrintOnce";

/** Where the printed report stands, for whatever it is drawn on. */
export interface PrintPageLook {
	readonly state: PrintPageState;
	readonly failure: PrintFailureLook;
	/** How many sections load something of their own, as far as is known; each gets the export some more time. */
	readonly sectionCount: number;
}
