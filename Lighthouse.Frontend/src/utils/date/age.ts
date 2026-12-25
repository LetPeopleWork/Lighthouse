import { differenceInCalendarDays, parseISO } from "date-fns";
import type { IWorkItem } from "../../models/WorkItem";
import { formatLocalDate } from "./localDate";

/**
 * The days from one calendar day (yyyy-MM-dd) to another, both counted. At least 1, so something that
 * started on the day asked about counts as one day old.
 */
export const daysBothEndsCounted = (first: string, last: string): number =>
	Math.max(1, differenceInCalendarDays(parseISO(last), parseISO(first)) + 1);

/** The age an item that has started had on the reader's calendar day `historicalDate`. */
export const calculateHistoricalAge = (
	item: IWorkItem,
	historicalDate: Date,
): number =>
	daysBothEndsCounted(
		item.startedDay as string,
		formatLocalDate(historicalDate),
	);
