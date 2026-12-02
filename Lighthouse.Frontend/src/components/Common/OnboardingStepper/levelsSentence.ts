import type { ILevel } from "../../../models/Levels/Level";

/** Names the levels in the words the organization gave them, whatever order they arrive in. */
export const levelsSentence = (levels: readonly ILevel[]): string => {
	const [where, above] = [...levels].sort((a, b) => a.ordinal - b.ordinal);
	const work = `${where.unitPlural} work on ${where.itemPlural}`;
	return above === undefined
		? `${work}.`
		: `${work}, which roll up into ${above.itemPlural} of ${above.unitPlural}.`;
};
