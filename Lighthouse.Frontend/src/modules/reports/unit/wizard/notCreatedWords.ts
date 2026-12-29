import type { RefusalWords } from "./refusalWords";

/** What one owner's line of a bulk run names: the refusal's words, and that owner. */
export interface NotCreatedWords extends RefusalWords {
	ownerName: string;
}
