import { type ILevel, inOrdinalOrder } from "../../../models/Levels/Level";

/**
 * What the dialog asks before the level is removed. Only when the leaf units are all that is left does it say so;
 * otherwise it names the level that becomes the top one, so nobody reads that the levels below go too.
 */
export const removeLevelQuestion = (
	level: ILevel,
	levels: readonly ILevel[],
): string => {
	const below = inOrdinalOrder(levels)
		.filter((each) => each.ordinal < level.ordinal)
		.at(-1);
	const leaf = inOrdinalOrder(levels)[0];
	if (below === undefined || below.ordinal === leaf.ordinal) {
		return `Remove the ${level.unitSingular} level? Lighthouse then shows ${leaf.unitPlural} only.`;
	}
	return `Remove the ${level.unitSingular} level? The ${below.unitSingular} level and the levels below it stay.`;
};
