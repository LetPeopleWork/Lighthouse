/** The whole number a reader typed as a number of days, or null while it is none. */
export const wholeDaysOf = (text: string): number | null => {
	const days = Number(text);
	return text.trim() !== "" && Number.isInteger(days) ? days : null;
};
