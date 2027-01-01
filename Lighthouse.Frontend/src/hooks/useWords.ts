import { useMemo } from "react";
import type { ItemWords } from "../models/Levels/ItemWords";
import {
	LEAF_UNITS_PLACE,
	PLACE_RIGHT_ABOVE_THE_LEAF_UNITS,
} from "../models/Levels/Level";
import type { LevelWords } from "../models/Levels/LevelWords";
import {
	type CountedUnits,
	countedUnitsPerLevel,
	itemNounOfLevel,
	itemWordsOfLevel,
	leafItemWords,
	leafUnitWords,
	type UnitWordsOfEveryLevel,
	unitNounOfEveryLevel,
	unitNounOfLevel,
	unitWordsOfEveryLevel,
	unitWordsOfLevel,
} from "../models/Levels/wordsOfLevel";
import type { IUnitsOnLevel } from "../models/WorkTracking/WorkTrackingSystemConnection";
import { useTerminology } from "../services/TerminologyContext";
import { useLevels } from "./useLevels";

export interface Words {
	/**
	 * None for a level above the two lowest that is not read, so the text says what it shows then. A caller that
	 * names no level gets the Terminology's words for the level right above the leaf units.
	 */
	readonly unit: (level: number | undefined) => LevelWords | undefined;
	readonly item: (level: number | undefined) => ItemWords | undefined;
	/** As `unit` and `item`, with a neutral noun where those have none. */
	readonly unitNoun: (level: number | undefined) => LevelWords;
	readonly itemNoun: (level: number | undefined) => ItemWords;
	readonly leafUnit: LevelWords;
	readonly countedUnits: (
		perLevel: readonly IUnitsOnLevel[],
	) => CountedUnits | undefined;
	/** None while the levels are not read, so the text says what it shows then. */
	readonly everyUnit: UnitWordsOfEveryLevel | undefined;
	/** As `everyUnit`, without the leaf unit. */
	readonly everyUpperUnit: UnitWordsOfEveryLevel | undefined;
	/** As `everyUnit`, with a neutral noun where that has none. */
	readonly everyUnitNoun: UnitWordsOfEveryLevel;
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
			unitNoun: (level) => unitNounOfLevel(...asked(level), getTerm),
			itemNoun: (level) => itemNounOfLevel(...asked(level), getTerm),
			leafUnit: leafUnitWords(answer, getTerm),
			countedUnits: (perLevel) =>
				countedUnitsPerLevel(answer, perLevel, getTerm),
			everyUnit: unitWordsOfEveryLevel(answer),
			everyUpperUnit: unitWordsOfEveryLevel(
				answer?.filter((each) => each.ordinal > LEAF_UNITS_PLACE),
			),
			everyUnitNoun: unitNounOfEveryLevel(answer),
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
