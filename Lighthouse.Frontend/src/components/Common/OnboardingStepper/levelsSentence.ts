import { type ILevel, inOrdinalOrder } from "../../../models/Levels/Level";

/** Names every level in the words the organization gave them, from the level where the work is done up, whatever order they arrive in. */
export const levelsSentence = (levels: readonly ILevel[]): string => {
	const [where, ...above] = inOrdinalOrder(levels);
	const work = `${where.unitPlural} work on ${where.itemPlural}`;
	const rollUps = above.map(
		(level) =>
			`, which roll up into ${level.itemPlural} of ${level.unitPlural}`,
	);
	return `${work}${rollUps.join("")}.`;
};
