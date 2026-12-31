import { useCallback } from "react";
import type { ItemWords } from "../models/Levels/ItemWords";
import {
	featureItemWords,
	itemWordsOfLevel,
} from "../models/Levels/wordsOfLevel";
import { useTerminology } from "../services/TerminologyContext";
import { useLevels } from "./useLevels";

/** The words of each level's items as the organisation named them; the Work Item and Feature terms stand in until the levels are read. */
export const useLevelItemWords = (): ((level: number) => ItemWords) => {
	const { answer } = useLevels();
	const { getTerm } = useTerminology();
	return useCallback(
		(level: number): ItemWords =>
			itemWordsOfLevel(answer, level, getTerm) ?? featureItemWords(getTerm),
		[answer, getTerm],
	);
};
