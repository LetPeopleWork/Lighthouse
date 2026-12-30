import { describe, expect, it } from "vitest";
import {
	type NamedSection,
	type SectionNameWords,
	sectionNameOf,
} from "./sectionName";

const words: SectionNameWords = {
	getTerm: (key) =>
		({ cycleTime: "Cycle Time", workItemAge: "Work Item Age", sle: "SLE" })[
			key
		] ?? key,
	sizedItems: "Initiatives",
	namedCycleTimeName: (id) => ({ 4: "Lead Time" })[id] ?? null,
};

type Settings = NamedSection["settings"];

const namesOfCopies = (
	chart: string,
	copies: readonly { settings?: Settings; title?: string }[],
): string[] => {
	const sections = copies.map((copy, index) => ({
		...copy,
		id: `s${index + 1}`,
		chart,
	}));
	return sections.map((section) =>
		sectionNameOf(section.title, "Chart", section, sections, words),
	);
};

describe("What tells the copies of a chart apart, in words", () => {
	it.each([
		[
			"throughput",
			"filtered",
			true,
			false,
			"filtered throughput",
			"all throughput",
		],
		[
			"work-in-progress-over-time",
			"wipLimitLine",
			true,
			false,
			"wip limit line",
			"no wip limit line",
		],
		[
			"cumulative-flow",
			"trendLine",
			true,
			false,
			"trend line",
			"no trend line",
		],
		[
			"percentiles-over-time",
			"percentilesOf",
			"work-item-age",
			"cycle-time-60",
			"Work Item Age",
			"Cycle Time 60 days",
		],
		["within-sle-over-time", "horizonDays", 30, 90, "30 days", "90 days"],
		[
			"process-behaviour-over-time",
			"metric",
			"arrivals",
			"feature-size",
			"Arrivals",
			"Initiatives Size",
		],
		[
			"process-behaviour-over-time",
			"metric",
			"work-in-progress",
			"work-item-age",
			"wip",
			"Work Item Age",
		],
		[
			"process-behaviour-over-time",
			"metric",
			"cycle-time",
			"throughput",
			"Cycle Time",
			"throughput",
		],
		[
			"cycle-time-scatterplot",
			"sleLine",
			true,
			false,
			"SLE line",
			"no SLE line",
		],
		[
			"cycle-time-scatterplot",
			"percentileLines",
			[95, 50],
			[],
			"50%, 95%",
			"no percentile lines",
		],
		[
			"cycle-time-scatterplot",
			"hideOutliers",
			true,
			false,
			"outliers hidden",
			"outliers shown",
		],
		[
			"work-item-aging",
			"ageLinesFrom",
			"work-item-age",
			"cycle-time",
			"Work Item Age lines",
			"Cycle Time lines",
		],
		[
			"work-item-aging",
			"background",
			"off",
			"pace-percentiles",
			"no background",
			"pace percentiles",
		],
		[
			"feature-size",
			"sizeAgainst",
			"estimate",
			"cycle-time",
			"Estimate",
			"Cycle Time",
		],
		[
			"feature-size",
			"sizeAgainst",
			"closed-date",
			"later-axis",
			"Closed Date",
			"later-axis",
		],
		[
			"feature-size",
			"states",
			["done", "to-do"],
			["doing"],
			"To Do, Done",
			"In Progress",
		],
	])("%s: %s set to %j and %j", (chart, member, one, other, first, second) => {
		const names = namesOfCopies(chart, [
			{ settings: { [member]: one } },
			{ settings: { [member]: other } },
		]);

		expect(names).toEqual([`Chart (${first})`, `Chart (${second})`]);
	});

	it("says every setting that differs, and none that is the same", () => {
		const names = namesOfCopies("cycle-time-scatterplot", [
			{ settings: { sleLine: true, hideOutliers: true } },
			{ settings: { sleLine: true, hideOutliers: false, namedCycleTime: 4 } },
		]);

		expect(names).toEqual([
			"Chart (outliers hidden)",
			"Chart (outliers shown, Lead Time)",
		]);
	});

	it("says nothing about a Cycle Time that is gone", () => {
		const names = namesOfCopies("cycle-time-scatterplot", [
			{},
			{ settings: { namedCycleTime: 99 } },
		]);

		expect(names).toEqual(["Chart", "Chart 2"]);
	});

	it("takes the same values in another order as the same", () => {
		const names = namesOfCopies("feature-size", [
			{ settings: { states: ["done", "doing"] } },
			{ settings: { states: ["doing", "done"] } },
		]);

		expect(names).toEqual(["Chart", "Chart 2"]);
	});

	it("numbers the copies of a chart without settings", () => {
		expect(namesOfCopies("throughput", [{}, {}])).toEqual(["Chart", "Chart 2"]);
	});

	it.each([
		["a title of its own", "Ours", ["Ours", "Chart"]],
		["a blank title", "  ", ["Chart", "Chart 2"]],
	])(
		"counts an earlier copy with %s only when it is named by the chart",
		(_what, title, expected) => {
			expect(namesOfCopies("throughput", [{ title }, {}])).toEqual(expected);
		},
	);
});
