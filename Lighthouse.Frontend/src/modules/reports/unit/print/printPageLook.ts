import type { PrintPageState } from "./printPageState";
import type { PrintFailureLook } from "./usePrintOnce";

/** Where the printed report stands, for whatever it is drawn on. */
export interface PrintPageLook {
	readonly state: PrintPageState;
	readonly failure: PrintFailureLook;
}
