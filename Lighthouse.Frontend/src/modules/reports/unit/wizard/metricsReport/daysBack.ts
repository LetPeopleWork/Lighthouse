import { wholeDaysOf } from "../wholeDays";

const MOST_DAYS_BACK = 3650;

/** Said by the wizard at the field, and for the server's refusal of the same. */
export const WRONG_DAYS_BACK = `Choose 1 to ${MOST_DAYS_BACK} days`;

/** How many days back a report reaches as it was typed, or null for a number the server would refuse. */
export const daysBackOf = (text: string): number | null => {
	const days = wholeDaysOf(text);
	return days !== null && days >= 1 && days <= MOST_DAYS_BACK ? days : null;
};

/** The days a report covers, as they stand after "last": "90 days", or "day" for one. */
export const daysInWords = (daysBack: number): string =>
	daysBack === 1 ? "day" : `${daysBack} days`;
