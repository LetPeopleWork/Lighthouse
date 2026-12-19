import { useCallback } from "react";
import type { LevelWords } from "../models/Levels/LevelWords";
import { TEAM_LEVEL } from "../models/Mapping/UnitLevel";
import { TERMINOLOGY_KEYS } from "../models/TerminologyKeys";
import { useTerminology } from "../services/TerminologyContext";
import { useLevels } from "./useLevels";

/** The words of each level as the organisation named them; the Team and Portfolio terms stand in until the levels are read. */
export const useLevelWords = (): ((level: number) => LevelWords) => {
	const levels = useLevels();
	const { getTerm } = useTerminology();
	const answer = levels.answer;
	return useCallback(
		(level: number): LevelWords => {
			const named = answer?.find((each) => each.level === level);
			if (named) {
				return {
					unitSingular: named.unitSingular,
					unitPlural: named.unitPlural,
				};
			}
			return termsOf(level, getTerm);
		},
		[answer, getTerm],
	);
};

const termsOf = (
	level: number,
	getTerm: (key: string) => string,
): LevelWords =>
	level === TEAM_LEVEL
		? {
				unitSingular: getTerm(TERMINOLOGY_KEYS.TEAM),
				unitPlural: getTerm(TERMINOLOGY_KEYS.TEAMS),
			}
		: {
				unitSingular: getTerm(TERMINOLOGY_KEYS.PORTFOLIO),
				unitPlural: getTerm(TERMINOLOGY_KEYS.PORTFOLIOS),
			};
