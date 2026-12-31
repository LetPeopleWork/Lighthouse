/** "A", "A and B", "A, B, and C". */
export const joinedWithAnd = (words: readonly string[]): string => {
	if (words.length <= 2) {
		return words.join(" and ");
	}
	return `${words.slice(0, -1).join(", ")}, and ${words.at(-1)}`;
};

/** "A", "A or B", "A, B or C". */
export const joinedWithOr = (words: readonly string[]): string =>
	words.length < 2
		? words.join("")
		: `${words.slice(0, -1).join(", ")} or ${words.at(-1)}`;
