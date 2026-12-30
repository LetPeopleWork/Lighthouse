import { describe, expect, it } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { everySection } from "../../../tests/ReportsTestKit";
import type {
	IReport,
	IReportSection,
	ReportMetricKey,
} from "../models/Report";
import type {
	IReportMetric,
	IThenAndNow,
	ReportMetricSide,
} from "../models/thenAndNowReport";
import {
	changeGroupLinesOf,
	closedLineOf,
	hiddenWorseLineOf,
	windowLineOf,
} from "./summaryLines";

const words: Record<string, string> = {
	[TERMINOLOGY_KEYS.CYCLE_TIME]: "Lead Time",
	[TERMINOLOGY_KEYS.THROUGHPUT]: "Delivery Rate",
	[TERMINOLOGY_KEYS.WIP]: "Work in Progress",
	[TERMINOLOGY_KEYS.WORK_ITEM_AGE]: "Ticket Age",
};
const getTerm = (key: string) => words[key] ?? key;
const itemWords = { itemSingular: "Ticket", itemPlural: "Tickets" };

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

const aReportWith = (
	metrics: IThenAndNow["metrics"],
	shownMetricKeys: ReportMetricKey[],
	sections: IReportSection[],
): IReport => {
	const aWindow = { start: "2026-06-01", end: "2026-07-31", lengthDays: 90 };
	return {
		id: 4,
		name: "Engagement start",
		templateKey: "then-and-now",
		ownerLevel: 1,
		ownerId: 7,
		createdOn: "2026-08-01",
		concurrencyToken: "token-1",
		shownMetricKeys,
		sections,
		notesInPdf: "NONE",
		thenAndNow: {
			thenWindow: aWindow,
			nowWindow: aWindow,
			thenRebuildable: true,
			metrics,
		},
	};
};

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

	it("gives the length alone where a day cannot be read", () => {
		expect(windowLineOf({ start: "", end: "2026-10-02", lengthDays: 90 })).toBe(
			"90 days",
		);
	});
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
		expect(closedLineOf(undefined, cycleTime, itemWords)).toBe(line);
	});

	it.each<[string, number, ReportMetricSide | undefined, string]>([
		["beside a Cycle Time", 52, percentiles(38), "52 Tickets closed"],
		["without a Cycle Time", 52, undefined, "52 Tickets closed"],
		["even when it is 0", 0, percentiles(38), "0 Tickets closed"],
	])(
		"is Throughput's total where that was captured, %s",
		(_, total, cycleTime, line) => {
			expect(
				closedLineOf({ total: shown(total, 90) }, cycleTime, itemWords),
			).toBe(line);
		},
	);

	it("comes from Cycle Time where Throughput has no total to show", () => {
		expect(
			closedLineOf(
				{ total: nothingFinished(null) },
				percentiles(38),
				itemWords,
			),
		).toBe("38 Tickets closed");
	});

	it.each<[string, ReportMetricSide | undefined]>([
		["neither Throughput nor Cycle Time was captured", undefined],
		["no percentile was", { p85: null, p70: null, p50: null }],
	])("is left out when %s", (_, cycleTime) => {
		expect(closedLineOf({}, cycleTime, itemWords)).toBeNull();
	});
});

describe("The CHANGE groups of the report's summary", () => {
	const better: IReportMetric = {
		atThen: { p85: shown(30, 12), average: shown(9, 90), total: shown(5, 90) },
		atNow: { p85: shown(20, 12), average: shown(7, 90), total: shown(9, 90) },
	};
	const worse: IReportMetric = {
		atThen: { average: shown(610, 90) },
		atNow: { average: shown(880, 90) },
	};
	const groupsOf = (
		metrics: IThenAndNow["metrics"],
		shownKeys: ReportMetricKey[],
	) =>
		changeGroupLinesOf(
			aReportWith(metrics, shownKeys, everySection()),
			getTerm,
		);

	it("names the metrics in the instance's words, as their panels are titled and in their order", () => {
		const metrics = {
			"cycle-time": better,
			throughput: better,
			wip: better,
			"work-item-age": worse,
		};

		expect(
			groupsOf(metrics, ["work-item-age", "wip", "throughput", "cycle-time"]),
		).toEqual([
			{
				kind: "improved",
				text: "Improved: Lead Time, Delivery Rate, Work in Progress",
			},
			{ kind: "worse", text: "Got worse: Total Ticket Age" },
		]);
	});

	it.each<[string, IThenAndNow["metrics"], ReportMetricKey[]]>([
		[
			"a metric the report does not show",
			{ "cycle-time": better, wip: worse },
			["cycle-time"],
		],
		[
			"a metric this version has no panel for",
			{
				"cycle-time": better,
				["a-later-metric" as ReportMetricKey]: better,
			},
			["cycle-time", "a-later-metric" as ReportMetricKey],
		],
		[
			"a shown metric the report never captured",
			{ "cycle-time": better, "work-item-age": null },
			["cycle-time", "wip", "work-item-age"],
		],
	])("lists %s in no group", (_, metrics, shownKeys) => {
		expect(groupsOf(metrics, shownKeys)).toEqual([
			{ kind: "improved", text: "Improved: Lead Time" },
		]);
	});
});

describe("The warning about hidden numbers that got worse", () => {
	const aged: IReportMetric = {
		atThen: { average: shown(610, 90), median: shown(600, 90) },
		atNow: { average: shown(880, 90), median: shown(870, 90) },
	};
	const slower: IReportMetric = {
		atThen: { total: shown(9, 90), perDay: shown(0.1, 90) },
		atNow: { total: shown(5, 90), perDay: shown(0.06, 90) },
	};
	const section = (id: string, ...numbers: string[]): IReportSection => ({
		id,
		metricSettings: { numbers },
	});

	it("names each metric as its panel is titled, its numbers with a capital, in the order of the sections", () => {
		const report = aReportWith(
			{ throughput: slower, "work-item-age": aged },
			["throughput", "work-item-age"],
			[section("work-item-age", "max"), section("throughput", "total")],
		);

		expect(hiddenWorseLineOf(report, getTerm)).toBe(
			"Not shown, but got worse: Total Ticket Age (Average, Median), Delivery Rate (Per day)",
		);
	});

	it.each<[string, ReportMetricKey[], IReportSection[]]>([
		[
			"every number that got worse is shown",
			["work-item-age"],
			[section("work-item-age", "average", "median")],
		],
		[
			"the metric is switched off as a whole",
			["throughput"],
			[
				section("throughput", "total", "perDay"),
				section("work-item-age", "max"),
			],
		],
	])("is not there when %s", (_, shownKeys, sections) => {
		const report = aReportWith(
			{ throughput: slower, "work-item-age": aged },
			shownKeys,
			sections,
		);

		expect(hiddenWorseLineOf(report, getTerm)).toBeNull();
	});
});
