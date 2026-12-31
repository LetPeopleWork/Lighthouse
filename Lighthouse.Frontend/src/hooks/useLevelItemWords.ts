import { useCallback } from "react";
import type { ItemWords } from "../models/Levels/ItemWords";
import {
	type ILevel,
	PLACE_RIGHT_ABOVE_THE_LEAF_UNITS,
} from "../models/Levels/Level";
import { TEAM_LEVEL } from "../models/Mapping/UnitLevel";
import { TERMINOLOGY_KEYS } from "../models/TerminologyKeys";
import { useTerminology } from "../services/TerminologyContext";
import { useLevels } from "./useLevels";

const NO_LEVELS: ILevel[] = [];

const levelBelow = (levels: ILevel[], own: ILevel): ILevel | undefined =>
	levels
		.filter((each) => each.ordinal < own.ordinal)
		.reduce<ILevel | undefined>(
			(nearest, each) =>
				nearest === undefined || each.ordinal > nearest.ordinal
					? each
					: nearest,
			undefined,
		);

/** The words of each level's items as the organisation named them; the Work Item and Feature terms stand in until the levels are read. */
export const useLevelItemWords = (): ((level: number) => ItemWords) => {
	const levels = useLevels();
	const { getTerm } = useTerminology();
	const all = levels.answer ?? NO_LEVELS;
	return useCallback(
		(level: number): ItemWords => {
			const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);
			const own = all.find((each) => each.level === level);
			if (own === undefined) {
				const isLeafLevel = level === TEAM_LEVEL;
				return {
					itemSingular: getTerm(
						isLeafLevel ? TERMINOLOGY_KEYS.WORK_ITEM : TERMINOLOGY_KEYS.FEATURE,
					),
					itemPlural: isLeafLevel
						? workItemsTerm
						: getTerm(TERMINOLOGY_KEYS.FEATURES),
					childItemPlural: workItemsTerm,
					// A level whose place is not known makes no claim about a setting it may not have.
					hasDefaultSize: false,
					sizedBy: null,
				};
			}
			const below = levelBelow(all, own);
			const hasDefaultSize = own.ordinal === PLACE_RIGHT_ABOVE_THE_LEAF_UNITS;
			return {
				itemSingular: own.itemSingular,
				itemPlural: own.itemPlural,
				childItemPlural: below?.itemPlural ?? workItemsTerm,
				hasDefaultSize,
				sizedBy:
					below === undefined || hasDefaultSize
						? null
						: { singular: below.itemSingular, plural: below.itemPlural },
			};
		},
		[all, getTerm],
	);
};
