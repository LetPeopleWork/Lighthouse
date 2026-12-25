import type { IWorkItem } from "../../../models/WorkItem";
import { calculateHistoricalAge } from "../../../utils/date/age";

/** The calendar day `offset` days after `start`, stepped on the reader's calendar rather than in 24 hours. */
export const dayOfRun = (start: Date, offset: number): Date => {
	const day = new Date(start);
	day.setDate(day.getDate() + offset);
	return day;
};

// An item without a start date has no age to add; counting it would turn the
// whole day's total into NaN and the chart would draw nothing.
export const totalAgeOfStartedItems = (
	items: IWorkItem[],
	historicalDate: Date,
): { totalAge: number; itemCount: number } => {
	const startedItems = items.filter((item) => item.startedDay != null);
	const totalAge = startedItems.reduce(
		(sum, item) => sum + calculateHistoricalAge(item, historicalDate),
		0,
	);
	return { totalAge, itemCount: startedItems.length };
};
