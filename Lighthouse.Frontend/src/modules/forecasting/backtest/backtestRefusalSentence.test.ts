import { describe, expect, it } from "vitest";

const sentences = import.meta.glob<Record<string, unknown>>(
	"./backtestRefusalSentence.ts",
	{ eager: true },
)["./backtestRefusalSentence.ts"];
const sentenceFor = sentences?.backtestRefusalSentence as (
	reason: string,
) => string;

describe("A backtest that is refused says", () => {
	it.each([
		["StartDate must be at least 14 days in the past.", "START_TOO_RECENT"],
		["EndDate must be at least 14 days after StartDate.", "PERIOD_TOO_SHORT"],
		[
			"HistoricalEndDate must not be after StartDate.",
			"HISTORY_ENDS_AFTER_START",
		],
		[
			"HistoricalStartDate must be before HistoricalEndDate.",
			"HISTORY_START_NOT_BEFORE_ITS_END",
		],
	])("%s", (sentence, reason) => {
		expect(
			sentenceFor,
			"WHAT: the module has no sentences for a refused backtest. WHY: the reader is told what to change in the words of before. HOW: export backtestRefusalSentence from backtest/backtestRefusalSentence.ts.",
		).toBeDefined();

		expect(sentenceFor(reason)).toBe(sentence);
	});
});
