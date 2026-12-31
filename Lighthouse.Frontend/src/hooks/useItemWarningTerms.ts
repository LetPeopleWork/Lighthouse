import { useCallback, useMemo } from "react";
import type { ItemWords } from "../models/Levels/ItemWords";
import type { LevelWords } from "../models/Levels/LevelWords";
import { TERMINOLOGY_KEYS } from "../models/TerminologyKeys";
import { useTerminology } from "../services/TerminologyContext";
import type { FeatureWarningTerms } from "../utils/features/featureWarningSentences";
import { useLevelItemWords } from "./useLevelItemWords";
import { useWords } from "./useWords";

/** The words for a list that belongs to no upper unit: its items sit right above the leaf units, as the terms name them. */
export const termsWithoutALevel = (
	getTerm: (key: string) => string,
): FeatureWarningTerms => ({
	featureTerm: getTerm(TERMINOLOGY_KEYS.FEATURE),
	childItemsTerm: getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
	portfolioTerm: getTerm(TERMINOLOGY_KEYS.PORTFOLIO),
	hasDefaultSize: true,
});

interface WordsOfTheOrganisation {
	getTerm: (key: string) => string;
	itemWordsOf: (level: number) => ItemWords;
	unitWordsOf: (level: number) => LevelWords;
}

/** The words an item's warnings are written in: those of its own level and of the items one level below. */
export const itemWarningTermsOf = (
	level: number | undefined,
	{ getTerm, itemWordsOf, unitWordsOf }: WordsOfTheOrganisation,
): FeatureWarningTerms => {
	if (level === undefined) {
		return termsWithoutALevel(getTerm);
	}
	const { itemSingular, childItemPlural, hasDefaultSize } = itemWordsOf(level);
	return {
		featureTerm: itemSingular,
		childItemsTerm: childItemPlural,
		portfolioTerm: unitWordsOf(level).unitSingular,
		hasDefaultSize,
	};
};

/** The warning words by level, for a list whose items sit on different levels. */
export const useItemWarningTermsByLevel = (): ((
	level: number | undefined,
) => FeatureWarningTerms) => {
	const { getTerm } = useTerminology();
	const itemWordsOf = useLevelItemWords();
	const { unit, rightAboveUnit } = useWords();
	const unitWordsOf = useCallback(
		(level: number) => unit(level) ?? rightAboveUnit,
		[unit, rightAboveUnit],
	);
	return useCallback(
		(level: number | undefined) =>
			itemWarningTermsOf(level, { getTerm, itemWordsOf, unitWordsOf }),
		[getTerm, itemWordsOf, unitWordsOf],
	);
};

/** The warning words of a list whose items all sit on one level. */
export const useItemWarningTerms = (
	level: number | undefined,
): FeatureWarningTerms => {
	const termsOf = useItemWarningTermsByLevel();
	return useMemo(() => termsOf(level), [termsOf, level]);
};
