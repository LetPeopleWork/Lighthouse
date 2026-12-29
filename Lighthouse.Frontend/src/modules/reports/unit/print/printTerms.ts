import type { ItemWords } from "../../../../models/Levels/ItemWords";
import type { LevelWords } from "../../../../models/Levels/LevelWords";

/** What the printed report needs of the instance's terms: reading them, and asking for them again, but never changing them. */
export interface PrintTerms {
	readonly getTerm: (key: string) => string;
	/** The organization's words for the units of each level. */
	readonly wordsOf: (level: number) => LevelWords;
	/** The organization's words for the items of each level. */
	readonly itemWordsOf: (level: number) => ItemWords;
	readonly isLoading: boolean;
	readonly error: string | null;
	readonly refetch: () => void;
}
