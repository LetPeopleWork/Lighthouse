import { type ReactNode, useMemo } from "react";
import { ItemSizeWord } from "../../../hooks/ItemSizeWord";
import { useLevelItemWords } from "../../../hooks/useLevelItemWords";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { TerminologyOverride } from "../../../services/TerminologyContext";

type WordsOfUnitProps = {
	readonly level: number;
	readonly children: ReactNode;
};

const WordsOfUpperUnit = ({ level, children }: WordsOfUnitProps) => {
	const { itemSingular, itemPlural, sizedBy } = useLevelItemWords()(level);
	const itemTerms = useMemo(
		() => ({
			[TERMINOLOGY_KEYS.FEATURE]: itemSingular,
			[TERMINOLOGY_KEYS.FEATURES]: itemPlural,
		}),
		[itemSingular, itemPlural],
	);
	return (
		<TerminologyOverride terms={itemTerms}>
			<ItemSizeWord.Provider value={sizedBy}>{children}</ItemSizeWord.Provider>
		</TerminologyOverride>
	);
};

/** Lets the charts inside speak of the items of a unit in the words of its own level. */
export const WordsOfUnit = ({ level, children }: WordsOfUnitProps) =>
	level === TEAM_LEVEL ? (
		children
	) : (
		<WordsOfUpperUnit level={level}>{children}</WordsOfUpperUnit>
	);
