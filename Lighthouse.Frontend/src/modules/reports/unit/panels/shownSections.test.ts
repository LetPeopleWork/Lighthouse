import { describe, expect, it } from "vitest";
import type { IReportSection, ReportMetricKey } from "../../models/Report";
import { shownSectionsOf } from "./shownSections";

const A_LATER_METRIC = "lead-time-distribution" as ReportMetricKey;

const section = (id: string, ...numbers: string[]): IReportSection => ({
	id,
	metricSettings: { numbers },
});
const ARRIVALS: IReportSection = { id: "arrivals", metricSettings: null };

/** "wip: median max | average min", or that this version cannot draw it. */
const readingOf = (
	sections: IReportSection[],
	shownMetricKeys: ReportMetricKey[],
) =>
	shownSectionsOf({ sections, shownMetricKeys }).map((shown) => {
		if (shown.panel === null) return `${shown.key}: cannot be drawn`;
		const words = (which: "shown" | "hidden") =>
			shown[which].map((line) => line.key).join(" ");
		return `${shown.key}: ${words("shown")} | ${words("hidden")}`;
	});

describe("the shown sections of a report", () => {
	it.each<[string, IReportSection[], ReportMetricKey[], string[]]>([
		[
			"splits a metric's numbers into shown and hidden, in the panel's order",
			[section("wip", "max", "median")],
			["wip"],
			["wip: median max | average min"],
		],
		[
			"shows a section without settings as a whole, with nothing hidden",
			[ARRIVALS],
			["arrivals"],
			["arrivals: gapPerDay | "],
		],
		[
			"keeps the order of the sections, not the order the metrics were ticked in",
			[section("wip", "min"), section("cycle-time", "p85")],
			["cycle-time", "wip"],
			["wip: min | average median max", "cycle-time: p85 | p95 p70 p50"],
		],
		[
			"leaves out a section that is not shown",
			[section("wip", "min"), ARRIVALS],
			["arrivals"],
			["arrivals: gapPerDay | "],
		],
		[
			"puts a shown metric without a section last",
			[ARRIVALS],
			[A_LATER_METRIC, "arrivals"],
			["arrivals: gapPerDay | ", "lead-time-distribution: cannot be drawn"],
		],
		[
			"keeps the place of a section this version has no panel for",
			[section(A_LATER_METRIC, "p85"), ARRIVALS],
			["arrivals", A_LATER_METRIC],
			["lead-time-distribution: cannot be drawn", "arrivals: gapPerDay | "],
		],
	])("%s", (_, sections, shownMetricKeys, reading) => {
		expect(readingOf(sections, shownMetricKeys)).toEqual(reading);
	});
});

describe("the numbers of Arrivals that are shown", () => {
	it.each<[string, IReportSection, string[]]>([
		["total alone", section("arrivals", "total"), ["total"]],
		["per day alone", section("arrivals", "perDay"), ["perDay"]],
		["both", section("arrivals", "perDay", "total"), ["total", "perDay"]],
		["no settings", ARRIVALS, ["total", "perDay"]],
	])(
		"keeps the gap judged, and hides nothing judged, with %s",
		(_, arrivals, chosen) => {
			const [shown] = shownSectionsOf({
				sections: [arrivals],
				shownMetricKeys: ["arrivals"],
			});

			expect(shown).toMatchObject({
				chosen,
				shown: [{ key: "gapPerDay" }],
				hidden: [],
			});
		},
	);
});
