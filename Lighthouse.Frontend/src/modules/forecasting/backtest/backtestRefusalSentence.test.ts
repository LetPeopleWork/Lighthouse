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
		["START_TOO_RECENT", "StartDate must be at least 14 days in the past."],
		["PERIOD_TOO_SHORT", "EndDate must be at least 14 days after StartDate."],
		[
			"HISTORY_ENDS_AFTER_START",
			"HistoricalEndDate must not be after StartDate.",
		],
		[
			"HISTORY_START_NOT_BEFORE_ITS_END",
			"HistoricalStartDate must be before HistoricalEndDate.",
		],
	])("for %s: %s", (reason, sentence) => {
		expect(
			sentenceFor,
			"WHAT: the module has no sentences for a refused backtest. WHY: the reader is told what to change in the words of before. HOW: export backtestRefusalSentence from backtest/backtestRefusalSentence.ts.",
		).toBeDefined();

		expect(sentenceFor(reason)).toBe(sentence);
	});
});
