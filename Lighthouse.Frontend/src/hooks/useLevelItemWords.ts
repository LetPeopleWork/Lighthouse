import { useCallback } from "react";
import type { ItemWords } from "../models/Levels/ItemWords";
import type { ILevel } from "../models/Levels/Level";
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
			const own = all.find((each) => each.level === level);
			if (own === undefined) {
				return level === TEAM_LEVEL
					? {
							itemSingular: getTerm(TERMINOLOGY_KEYS.WORK_ITEM),
							itemPlural: getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
							sizedBy: null,
						}
					: {
							itemSingular: getTerm(TERMINOLOGY_KEYS.FEATURE),
							itemPlural: getTerm(TERMINOLOGY_KEYS.FEATURES),
							sizedBy: null,
						};
			}
			const below = levelBelow(all, own);
			return {
				itemSingular: own.itemSingular,
				itemPlural: own.itemPlural,
				sizedBy:
					below === undefined || below.level === TEAM_LEVEL
						? null
						: { singular: below.itemSingular, plural: below.itemPlural },
			};
		},
		[all, getTerm],
	);
};
