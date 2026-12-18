import type { LevelWords } from "./LevelWords";

/** Says how many units of a level a free license allows, in the level's own word for one or several. */
export const freeLimitSentence = (limit: number, words: LevelWords): string => {
	const unit = limit === 1 ? words.unitSingular : words.unitPlural;
	return `Free users can only create up to ${limit} ${unit.toLowerCase()}`;
};
