import type { BacktestRefusalReason } from "../../../generated/graphql";

const SENTENCES: Record<BacktestRefusalReason, string> = {
	START_TOO_RECENT: "StartDate must be at least 14 days in the past.",
	PERIOD_TOO_SHORT: "EndDate must be at least 14 days after StartDate.",
	HISTORY_ENDS_AFTER_START: "HistoricalEndDate must not be after StartDate.",
	HISTORY_START_NOT_BEFORE_ITS_END:
		"HistoricalStartDate must be before HistoricalEndDate.",
};

export const backtestRefusalSentence = (
	reason: BacktestRefusalReason,
): string => SENTENCES[reason];
