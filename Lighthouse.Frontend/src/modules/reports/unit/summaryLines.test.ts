import { describe, expect, it } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { ReportMetricSide } from "../models/Report";
import { closedLineOf, windowLineOf } from "./summaryLines";

const words: Record<string, string> = {
	[TERMINOLOGY_KEYS.WORK_ITEM]: "Ticket",
	[TERMINOLOGY_KEYS.WORK_ITEMS]: "Tickets",
};
const getTerm = (key: string) => words[key] ?? key;

const shown = (value: number, sampleSize: number) => ({
	value,
	sampleSize,
	absentReason: null,
});
const nothingFinished = (sampleSize: number | null) => ({
	value: null,
	sampleSize,
	absentReason: "no-finished-items" as const,
});

const percentiles = (size: number): ReportMetricSide => ({
	p85: shown(21, size),
	p70: shown(10, size),
	p50: shown(5, size),
});

describe("The line naming a window of the report's summary", () => {
	it.each([
		["2026-07-16", "2026-10-13", 90, "16 Jul – 13 Oct 2026 · 90 days"],
		["2025-12-20", "2026-01-13", 25, "20 Dec 2025 – 13 Jan 2026 · 25 days"],
		["2025-10-02", "2025-12-30", 90, "2 Oct – 30 Dec 2025 · 90 days"],
		["2026-06-01", "2026-07-31", 90, "1 Jun – 31 Jul 2026 · 90 days"],
		["2026-10-02", "2026-10-02", 1, "2 Oct – 2 Oct 2026 · 1 day"],
	])(
		"reads %s to %s of %i days, a year written once where both ends share it",
		(start, end, lengthDays, line) => {
			expect(windowLineOf({ start, end, lengthDays })).toBe(line);
		},
	);
});

describe("The count of closed Work Items in the report's summary", () => {
	it.each<[string, ReportMetricSide, string]>([
		[
			"the first percentile that has any, the 85th recorded as never captured",
			{ p85: null, p70: shown(10, 4), p50: shown(5, 4) },
			"4 Tickets closed",
		],
		[
			"a side whose 85th was never kept",
			{ p70: shown(10, 38), p50: shown(5, 38) },
			"38 Tickets closed",
		],
		[
			"a side with no finished Work Items",
			{
				p85: nothingFinished(null),
				p70: nothingFinished(null),
				p50: nothingFinished(null),
			},
			"0 Tickets closed",
		],
		[
			"percentiles resting on no Work Items",
			{
				p85: nothingFinished(0),
				p70: nothingFinished(0),
				p50: nothingFinished(0),
			},
			"0 Tickets closed",
		],
		["a single Work Item, in the singular", percentiles(1), "1 Ticket closed"],
	])("comes from Cycle Time without Throughput: %s", (_, cycleTime, line) => {
		expect(closedLineOf(undefined, cycleTime, getTerm)).toBe(line);
	});

	it.each<[string, number, ReportMetricSide | undefined, string]>([
		["beside a Cycle Time", 52, percentiles(38), "52 Tickets closed"],
		["without a Cycle Time", 52, undefined, "52 Tickets closed"],
		["even when it is 0", 0, percentiles(38), "0 Tickets closed"],
	])(
		"is Throughput's total where that was captured, %s",
		(_, total, cycleTime, line) => {
			expect(
				closedLineOf({ total: shown(total, 90) }, cycleTime, getTerm),
			).toBe(line);
		},
	);

	it("is left out when neither Throughput nor Cycle Time was captured", () => {
		expect(closedLineOf(undefined, undefined, getTerm)).toBeNull();
	});
});
