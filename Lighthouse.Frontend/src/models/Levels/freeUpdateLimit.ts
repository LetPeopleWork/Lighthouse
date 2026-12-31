import { TEAM_LEVEL } from "../Mapping/UnitLevel";
import { PLACE_RIGHT_ABOVE_THE_LEAF_UNITS } from "./Level";
import type { LevelWords } from "./LevelWords";

/** How many units of a level a free license lets refresh. The server allows none above the second level. */
export const unitsFreeUsersMayUpdate = (level: number): number => {
	if (level === TEAM_LEVEL) {
		return 3;
	}
	// The id of the level right above the leaf units is its place.
	return level === PLACE_RIGHT_ABOVE_THE_LEAF_UNITS ? 1 : 0;
};

export const freeUpdateSentence = (
	level: number,
	words: LevelWords | undefined,
): string => {
	if (words === undefined) {
		return "Free users cannot update at this level";
	}
	const limit = unitsFreeUsersMayUpdate(level);
	if (limit === 0) {
		return `Free users cannot update ${words.unitPlural.toLowerCase()}`;
	}
	const unit = limit === 1 ? words.unitSingular : words.unitPlural;
	return `Free users can only update up to ${limit} ${unit.toLowerCase()}`;
};
