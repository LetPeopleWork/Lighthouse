import { useLevels } from "../../../hooks/useLevels";
import type { LevelWords } from "./ConnectionMappingLevels";

/** The words of each level as the organisation named them; the stored key stands in until the levels are read. */
export const useLevelWords = (): ((level: string) => LevelWords) => {
	const levels = useLevels();
	return (level) => {
		const named = levels.answer?.find((each) => each.level === level);
		return named
			? { unitSingular: named.unitSingular, unitPlural: named.unitPlural }
			: { unitSingular: level, unitPlural: `${level}s` };
	};
};
