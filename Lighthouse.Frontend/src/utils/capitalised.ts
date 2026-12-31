/** A word as a heading starts with it; the plain "items" is written small in a sentence. */
export const capitalised = (word: string): string =>
	word.charAt(0).toUpperCase() + word.slice(1);
