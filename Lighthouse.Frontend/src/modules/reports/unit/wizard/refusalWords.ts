/** What a refusal's sentence may name: the server's bounds, the instance's own words, the owner and the window entered. */
export interface RefusalWords {
	minimumLengthDays: number;
	earliestStart: string | null;
	ownerTerm: string;
	workItemsTerm: string;
	/** The unit's name, when the wizard was opened on one. */
	ownerName?: string;
	/** The length Then was entered with, when it is a whole number of days. */
	thenLengthDays?: number;
	/** The type of the report, by the title the wizard shows. */
	typeTitle?: string;
}
