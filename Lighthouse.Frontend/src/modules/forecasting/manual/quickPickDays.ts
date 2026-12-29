import dayjs from "dayjs";

const FRIDAY = 5;
const DAYS_IN_A_WEEK = 7;

/** Friday is the end of the working week, so on a Saturday it is the Friday after. */
export const endOfWeek = (): dayjs.Dayjs => {
	const today = dayjs();
	return today.add(
		(FRIDAY - today.day() + DAYS_IN_A_WEEK) % DAYS_IN_A_WEEK,
		"day",
	);
};

export const endOfMonth = (): dayjs.Dayjs => dayjs().endOf("month");
