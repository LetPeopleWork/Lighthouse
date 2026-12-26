/** The calendar day `offset` days after `start`, stepped on the reader's calendar rather than in 24 hours. */
export const dayOfRun = (start: Date, offset: number): Date => {
	const day = new Date(start);
	day.setDate(day.getDate() + offset);
	return day;
};
