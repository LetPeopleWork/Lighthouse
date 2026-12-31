/** The words a note on an upper unit's page counts and names in: the items of the unit's level, and its units. */
export interface NoteWords {
	readonly item: string;
	readonly items: string;
	readonly unit: string;
}

export const withoutParentSentence = (
	count: number,
	{ item, items }: NoteWords,
): string =>
	count === 1
		? `1 ${item} has no parent on the next level up.`
		: `${count} ${items} have no parent on the next level up.`;

export const heldElsewhereSentence = (
	count: number,
	{ item, items, unit }: NoteWords,
): string =>
	count === 1
		? `1 ${item} your query returns belongs to another ${unit}.`
		: `${count} ${items} your query returns belong to another ${unit}.`;
