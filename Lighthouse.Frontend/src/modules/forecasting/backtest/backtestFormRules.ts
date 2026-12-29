import type { Dayjs } from "dayjs";

export type HistoricalMode = "rolling" | "dateRange";

export interface PickedDays {
	startDate: Dayjs | null;
	endDate: Dayjs | null;
	historicalFixedStartDate: Dayjs | null;
	historicalFixedEndDate: Dayjs | null;
}

/** The days each picker of the form lets the reader choose from. */
export const dateLimitsOf = (today: Dayjs, picked: PickedDays) => {
	const earliest = today.subtract(365, "day");
	const latestStart = today.subtract(14, "day");
	return {
		startAtLeast: earliest,
		startAtMost: picked.endDate?.subtract(14, "day") ?? latestStart,
		endAtLeast: picked.startDate?.add(14, "day") ?? earliest,
		endAtMost: today,
		historyStartAtMost:
			picked.historicalFixedEndDate?.subtract(1, "day") ?? earliest,
		historyEndAtLeast:
			picked.historicalFixedStartDate?.add(1, "day") ?? earliest,
		historyEndAtMost: picked.startDate?.subtract(1, "day") ?? latestStart,
	};
};

export const isFormComplete = (
	form: PickedDays & {
		historicalMode: HistoricalMode;
		historicalWindowDays: number | "";
	},
): boolean => {
	if (form.startDate === null || form.endDate === null) {
		return false;
	}
	if (form.historicalMode === "dateRange") {
		return (
			form.historicalFixedStartDate !== null &&
			form.historicalFixedEndDate !== null
		);
	}
	const days = form.historicalWindowDays;
	return typeof days === "number" && Number.isFinite(days) && days > 0;
};

/** The window a reader who leaves the field is given; none when there is no number to correct. */
export const windowDaysInRange = (days: number | ""): number | null =>
	typeof days === "number" && Number.isFinite(days)
		? Math.max(1, Math.min(365, days))
		: null;
