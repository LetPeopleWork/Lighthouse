import { useLevels } from "../../../hooks/useLevels";
import { TEAM_LEVEL, type UnitLevel } from "../../../models/Mapping/UnitLevel";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";
import type { LevelWords } from "./ConnectionMappingLevels";

/** The words of each level as the organisation named them; the Team and Portfolio terms stand in until the levels are read. */
export const useLevelWords = (): ((level: UnitLevel) => LevelWords) => {
	const levels = useLevels();
	const { getTerm } = useTerminology();
	const termsOf = (level: UnitLevel): LevelWords => {
		if (level === TEAM_LEVEL) {
			return {
				unitSingular: getTerm(TERMINOLOGY_KEYS.TEAM),
				unitPlural: getTerm(TERMINOLOGY_KEYS.TEAMS),
			};
		}
		return {
			unitSingular: getTerm(TERMINOLOGY_KEYS.PORTFOLIO),
			unitPlural: getTerm(TERMINOLOGY_KEYS.PORTFOLIOS),
		};
	};
	return (level) => {
		const named = levels.answer?.find((each) => each.level === level);
		return named
			? { unitSingular: named.unitSingular, unitPlural: named.unitPlural }
			: termsOf(level);
	};
};
