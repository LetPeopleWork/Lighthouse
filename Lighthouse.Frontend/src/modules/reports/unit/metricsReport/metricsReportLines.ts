import { format } from "date-fns";
import { parseLocalDate } from "../../../../utils/date/localDate";
import type { IMetricsReportContent } from "../../models/metricsReport";
import { LONG_DAY, LONG_MOMENT } from "../wizard/longDay";
import { daysInWords } from "../wizard/metricsReport/daysBack";

const dayIn = (day: string, pattern: string): string => {
	const date = parseLocalDate(day);
	return date === null ? day : format(date, pattern);
};

const daysOf = (from: string, to: string): string => {
	if (from === to) return dayIn(to, LONG_DAY);
	const isWithinAYear = from.slice(0, 4) === to.slice(0, 4);
	return `${dayIn(from, isWithinAYear ? "d MMM" : LONG_DAY)} to ${dayIn(to, LONG_DAY)}`;
};

/** "Last 90 days, 5 Jul to 2 Oct 2026", with both years where they differ and the one day alone. */
export const rangeLineOf = ({
	daysBack,
	from,
	to,
}: Pick<IMetricsReportContent, "daysBack" | "from" | "to">): string =>
	`Last ${daysInWords(daysBack)}, ${daysOf(from, to)}`;

/** When the data of the unit last changed; a unit that was never updated has no such moment. */
export const updatedLineOf = (updatedAt: number): string =>
	updatedAt > 0
		? `Data updated ${format(updatedAt, LONG_MOMENT)}`
		: "Data not updated yet";
