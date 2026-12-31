/** "A", "A and B", "A, B, and C". */
export const joinedWithAnd = (words: readonly string[]): string => {
	if (words.length <= 2) {
		return words.join(" and ");
	}
	return `${words.slice(0, -1).join(", ")}, and ${words.at(-1)}`;
};

const joinedBeforeTheLast = (
	words: readonly string[],
	conjunction: "and" | "or",
): string =>
	words.length < 2
		? words.join("")
		: `${words.slice(0, -1).join(", ")} ${conjunction} ${words.at(-1)}`;

/** "A", "A or B", "A, B or C". */
export const joinedWithOr = (words: readonly string[]): string =>
	joinedBeforeTheLast(words, "or");

/** "A", "A and B", "A, B and C": the style of the texts that name every level. */
export const listedWithAnd = (words: readonly string[]): string =>
	joinedBeforeTheLast(words, "and");
