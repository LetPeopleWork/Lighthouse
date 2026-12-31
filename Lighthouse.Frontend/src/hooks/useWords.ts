import { useMemo } from "react";
import type { ItemWords } from "../models/Levels/ItemWords";
import { PLACE_RIGHT_ABOVE_THE_LEAF_UNITS } from "../models/Levels/Level";
import type { LevelWords } from "../models/Levels/LevelWords";
import {
	itemWordsOfLevel,
	leafItemWords,
	leafUnitWords,
	rightAboveUnitWords,
	unitWordsOfLevel,
} from "../models/Levels/wordsOfLevel";
import { useTerminology } from "../services/TerminologyContext";
import { useLevels } from "./useLevels";

export interface Words {
	/**
	 * None for a level above the two lowest that is not read, so the text says what it shows then. A caller that
	 * names no level gets the Terminology's words for the level right above the leaf units.
	 */
	readonly unit: (level: number | undefined) => LevelWords | undefined;
	readonly item: (level: number | undefined) => ItemWords | undefined;
	readonly leafUnit: LevelWords;
	/** What a text borrows for a higher level that is not read. */
	readonly rightAboveUnit: LevelWords;
}

/** The way to the words of a unit and of its items. */
export const useWords = (): Words => {
	const { answer } = useLevels();
	const { getTerm } = useTerminology();
	return useMemo(() => {
		const asked = (level: number | undefined) =>
			level === undefined
				? ([undefined, PLACE_RIGHT_ABOVE_THE_LEAF_UNITS] as const)
				: ([answer, level] as const);
		return {
			unit: (level) => unitWordsOfLevel(...asked(level), getTerm),
			item: (level) => itemWordsOfLevel(...asked(level), getTerm),
			leafUnit: leafUnitWords(answer, getTerm),
			rightAboveUnit: rightAboveUnitWords(getTerm),
		};
	}, [answer, getTerm]);
};

/**
 * The words of the leaf unit and its items from the Terminology, which has them without the levels being read. For
 * a part that is shown where the levels are not asked for.
 */
export const useLeafWords = (): {
	readonly unit: LevelWords;
	readonly item: ItemWords;
} => {
	const { getTerm } = useTerminology();
	return {
		unit: leafUnitWords(undefined, getTerm),
		item: leafItemWords(undefined, getTerm),
	};
};
