import { describe, expect, it } from "vitest";
import offeredCharts from "../../../samples/report-charts.json";
import { definitionOf, typesForSeveralUnits } from "../reportTypes";
import type { MetricsReportDraft } from "./metricsReportDraft";

/** What each ready-made start fills in, for a unit of each level and for several units at once. */

type Offered = "leaf" | "upper" | "several";

const settingsOf: Record<string, string[]> = {
	"cycle-time-scatterplot": [
		"sleLine",
		"percentileLines",
		"hideOutliers",
		"namedCycleTime",
	],
	"work-item-aging": [
		"sleLine",
		"percentileLines",
		"ageLinesFrom",
		"background",
	],
	"work-in-progress-over-time": ["wipLimitLine"],
	"within-sle-over-time": ["horizonDays"],
};

/** The columns the server offers for the two lists a start holds; an upper unit has fewer. */
const columnsOn = (role: Offered): Record<string, string[]> => ({
	"work-item-aging": [
		"name",
		"state",
		"workItemAge",
		...(role === "leaf" ? ["sleRisk", "blockedSince"] : []),
	],
	"blocked-over-time": [
		"name",
		"workItemAge",
		...(role === "leaf" ? ["blockedSince"] : []),
	],
});

/** Several units are offered what every one of them has. */
const chartsOn = (role: Offered): string[] =>
	role === "several"
		? offeredCharts.upper.filter((key) => offeredCharts.leaf.includes(key))
		: offeredCharts[role];

const contextOf = (role: Offered) => ({
	getTerm: (key: string) => key,
	templates: {
		today: "2026-10-02",
		earliestStart: null,
		minimumLengthDays: 1,
		templates: [
			{
				templateKey: "metrics" as const,
				metrics: [],
				charts: chartsOn(role).map((key) => ({
					key,
					settings: settingsOf[key] ?? [],
					columns: columnsOn(role)[key] ?? [],
				})),
			},
		],
	},
});

const starts = () => definitionOf("metrics").starts ?? [];

const filledBy = (name: string, role: Offered): MetricsReportDraft => {
	const start = starts().find((offered) => offered.name === name);
	expect(start, `the start '${name}'`).toBeDefined();
	return (start as NonNullable<typeof start>).draft(contextOf(role));
};

/** A section as it is drawn: what is left out counts as the server reads it. */
const shownOf = ({
	chart,
	showChart,
	settings,
	list,
}: MetricsReportDraft["sections"][number]) => ({
	chart,
	showChart: showChart ?? true,
	settings: Object.fromEntries(
		Object.entries(settings ?? {}).filter(([, value]) => value != null),
	),
	list: list ? { ...list, first: list.first ?? null } : null,
});

const chart = (name: string, settings: object = {}) => ({
	chart: name,
	showChart: true,
	settings,
	list: null,
});

const percentiles = [50, 85];

const daily = (role: Offered) => [
	{
		...chart("work-item-aging", {
			sleLine: true,
			percentileLines: percentiles,
		}),
		list: {
			columns:
				role === "leaf"
					? ["name", "state", "workItemAge", "sleRisk"]
					: ["name", "state", "workItemAge"],
			orderBy: role === "leaf" ? "sleRisk" : "workItemAge",
			descending: true,
			first: 5,
		},
	},
	{
		...chart("blocked-over-time"),
		showChart: false,
		// Where the level has no date to order by, either direction by name will do.
		list:
			role === "leaf"
				? {
						columns: ["name", "blockedSince"],
						orderBy: "blockedSince",
						descending: false,
						first: null,
					}
				: {
						columns: ["name"],
						orderBy: "name",
						descending: expect.any(Boolean),
						first: null,
					},
	},
	chart("work-in-progress-over-time", { wipLimitLine: true }),
	chart("throughput"),
];

const predictable = () => [
	chart("cycle-time-scatterplot", {
		sleLine: true,
		percentileLines: percentiles,
	}),
	chart("within-sle-over-time", { horizonDays: 30 }),
	chart("throughput-process-behaviour"),
	chart("cycle-time-process-behaviour"),
	chart("predictability-score"),
];

const howAreWeDoing = (role: Offered) => [
	chart("throughput"),
	chart("arrivals"),
	chart("cycle-time-scatterplot", { percentileLines: percentiles }),
	chart("time-per-state"),
	chart("total-work-item-age-over-time"),
	chart("work-distribution"),
	...(role === "upper" ? [chart("feature-size-process-behaviour")] : []),
];

describe("the ready-made starts of a metrics report", () => {
	it("are Daily, Are we predictable? and How are we doing?", () => {
		expect(starts().map(({ name }) => name)).toEqual([
			"Daily",
			"Are we predictable?",
			"How are we doing?",
		]);
		expect(new Set(starts().map(({ key }) => key)).size).toBe(3);
	});

	it.each<[string, Offered, string, (role: Offered) => object[]]>([
		["Daily", "leaf", "30", daily],
		["Daily", "upper", "30", daily],
		["Daily", "several", "30", daily],
		["Are we predictable?", "leaf", "90", predictable],
		["Are we predictable?", "upper", "90", predictable],
		["Are we predictable?", "several", "90", predictable],
		["How are we doing?", "leaf", "90", howAreWeDoing],
		["How are we doing?", "upper", "90", howAreWeDoing],
		["How are we doing?", "several", "90", howAreWeDoing],
	])(
		"%s fills in days, sections and name for %s units",
		(name, role, daysBack, sections) => {
			const draft = filledBy(name, role);

			expect({ daysBack: draft.daysBack, name: draft.name }).toEqual({
				daysBack,
				name,
			});
			expect(draft.sections.map(shownOf)).toEqual(sections(role));
			expect(new Set(draft.sections.map(({ id }) => id)).size).toBe(
				draft.sections.length,
			);
		},
	);
});

describe("a metrics report", () => {
	it("can be made for several units at once", () => {
		expect(typesForSeveralUnits).toContain("metrics");
	});
});
