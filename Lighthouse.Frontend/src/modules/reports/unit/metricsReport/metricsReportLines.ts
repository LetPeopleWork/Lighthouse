import { format } from "date-fns";
import type { WidgetStatus } from "../../../../pages/Common/MetricsView/widgetStatus";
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

/**
 * When the data of the unit last changed; a unit that was never updated has no such moment. While the unit is being read, the
 * moment known from before is not told as if it were current.
 */
export const updatedLineOf = ({
	unit,
	status,
}: {
	readonly unit: { readonly updatedAt: number } | null;
	readonly status: WidgetStatus;
}): string => {
	if (status === "error") return "Could not load when the data was updated";
	if (unit === null || status === "loading") return "Data updated …";
	return unit.updatedAt > 0
		? `Data updated ${format(unit.updatedAt, LONG_MOMENT)}`
		: "Data not updated yet";
};
