import { describe, expect, it } from "vitest";
import {
	getWidgetInfo,
	type WidgetInfoEntry,
	widgetInfoMetadata,
} from "./widgetInfoMetadata";

const DOCS_BASE = "https://docs.lighthouse.letpeople.work/metrics";

describe("widgetInfoMetadata", () => {
	it("provides an entry for every widget that buildWidgetNodes produces", () => {
		const expectedWidgetKeys = [
			"wipOverview",
			"blockedOverview",
			"staleOverview",
			"featuresWorkedOnOverview",
			"predictabilityScore",
			"predictabilityScoreDetails",
			"percentiles",
			"workItemAgePercentiles",
			"totalWorkItemAge",
			"throughput",
			"cycleScatter",
			"workDistribution",
			"aging",
			"loadBalanceMatrix",
			"wipOverTime",
			"totalWorkItemAgeOverTime",
			"stacked",
			"estimationVsCycleTime",
			"featureSize",
			"throughputPbc",
			"wipPbc",
			"totalWorkItemAgePbc",
			"cycleTimePbc",
			"featureSizePbc",
			"arrivals",
			"arrivalsPbc",
			"totalThroughput",
			"totalArrivals",
			"featureSizePercentiles",
		];

		for (const key of expectedWidgetKeys) {
			expect(widgetInfoMetadata[key]).toBeDefined();
		}
	});

	it("every entry has a non-empty description and a valid learnMoreUrl", () => {
		for (const [, entry] of Object.entries(widgetInfoMetadata) as [
			string,
			WidgetInfoEntry,
		][]) {
			expect(entry.description.length).toBeGreaterThan(0);
			expect(entry.learnMoreUrl).toContain(DOCS_BASE);
			expect(entry.learnMoreUrl).toMatch(/#.+/);
			// statusGuidance is optional: widgets without a RAG status indicator
			// (e.g. Work Item Age Percentiles) omit it. When present it must be complete.
			if (entry.statusGuidance) {
				expect(entry.statusGuidance.sustain.length).toBeGreaterThan(0);
				expect(entry.statusGuidance.observe.length).toBeGreaterThan(0);
				expect(entry.statusGuidance.act.length).toBeGreaterThan(0);
			}
		}
	});

	it("sends a reader of the Work Item Age percentiles to their own section of the docs", () => {
		expect(getWidgetInfo("workItemAgePercentiles")?.learnMoreUrl).toBe(
			`${DOCS_BASE}/flow-overview.html#work-item-age-percentiles`,
		);
	});

	it("says that a blocked item counts as stale once it is blocked for long enough", () => {
		expect(getWidgetInfo("staleOverview")?.description).toBe(
			"Number of items that have been in their current state longer than the staleness threshold, or blocked for at least the blocked staleness threshold. The goal is always zero stale items.",
		);
	});

	it("getWidgetInfo returns the entry for a known widget key", () => {
		const info = getWidgetInfo("throughput");
		expect(info).toBeDefined();
		expect(info?.description).toBeTruthy();
		expect(info?.learnMoreUrl).toContain(DOCS_BASE);
	});

	it("getWidgetInfo returns undefined for an unknown widget key", () => {
		expect(getWidgetInfo("nonexistent")).toBeUndefined();
	});

	it("stateTimeCumulative has a description, a cumulative-time-per-state learn-more URL, and sustain/observe/act guidance", () => {
		const info = getWidgetInfo("stateTimeCumulative");
		expect(info).toBeDefined();
		expect(info?.description.length).toBeGreaterThan(0);
		expect(info?.learnMoreUrl).toBe(
			`${DOCS_BASE}/flow-metrics.html#cumulative-time-per-state`,
		);
		expect(info?.statusGuidance?.sustain).toBe(
			"No single state holds 40% or more of the total time.",
		);
		expect(info?.statusGuidance?.observe).toBe(
			"One state holds between 40% and 60% of the total time.",
		);
		expect(info?.statusGuidance?.act).toBe(
			"One state holds more than 60% of the total time, or no time is in scope. Investigate the bottleneck or widen the filter.",
		);
	});

	describe.each(["featureSize", "featureSizePercentiles"])(
		"%s status guidance",
		(widgetKey) => {
			// Renamed terms, so a sentence that still hard-codes the default word cannot pass.
			const renamedTerms = {
				feature: "Bet",
				features: "Bets",
				team: "Squad",
				workItems: "Tasks",
				cycleTime: "Lead Time",
			};

			it("on a Team speaks of this Team's share in the Team's own words", () => {
				const info = getWidgetInfo(widgetKey, {
					kind: "team",
					terms: renamedTerms,
				});

				expect(info?.statusGuidance).toEqual({
					sustain:
						"All active Bets are within the expected size range, counting only this Squad's Tasks. No action needed.",
					observe:
						"One or more active Bets exceed the 70th percentile size, counting only this Squad's Tasks. Consider splitting to deliver in smaller slices.",
					act: "At least one active Bet exceeds the 85th percentile size, counting only this Squad's Tasks. Look to split or close it as soon as possible.",
				});
			});

			it("on an upper unit speaks of its own items in its own words", () => {
				const info = getWidgetInfo(widgetKey, {
					kind: "portfolio",
					terms: renamedTerms,
				});

				expect(info?.statusGuidance).toEqual({
					sustain:
						"All active Bets are within the expected size range. No action needed.",
					observe:
						"One or more active Bets exceed the 70th percentile size. Consider splitting to deliver in smaller slices.",
					act: "At least one active Bet exceeds the 85th percentile size. Look to split or close it as soon as possible.",
				});
			});
		},
	);

	describe("on a unit whose items are sized by the items one level below", () => {
		const upperTerms = {
			feature: "Bet",
			features: "Bets",
			team: "Squad",
			workItems: "Tasks",
			cycleTime: "Lead Time",
			sizedBy: "Epics",
		};
		const upper = { kind: "portfolio" as const, terms: upperTerms };

		it("names its items and what their size counts in every size text", () => {
			expect(getWidgetInfo("featureSize", upper)?.description).toBe(
				"Bet sizes on a scatter plot, filterable by state, to spot size/cycle-time correlations. The size of a Bet is the number of its Epics.",
			);
			expect(getWidgetInfo("featureSizePercentiles", upper)?.description).toBe(
				"Size distribution percentiles for completed Bets with trend comparison to the previous period. The size of a Bet is the number of its Epics.",
			);
			expect(getWidgetInfo("featureSizePbc", upper)?.description).toBe(
				"Process Behaviour Chart for Bet size, highlighting special-cause variation in Bet scope. The size of a Bet is the number of its Epics.",
			);
		});

		it("speaks of the WIP limit of its own items", () => {
			const info = getWidgetInfo("workDistribution", upper);

			expect(info?.description).toBe(
				"Breakdown of Tasks by their parent Bet to see where effort is concentrated.",
			);
			expect(info?.statusGuidance?.sustain).toBe(
				"Work is spread within the Bet WIP limit and fewer than 20% of items are unlinked.",
			);
		});
	});

	it("words the items with the seeded terms when no owner is given", () => {
		expect(getWidgetInfo("featuresWorkedOnOverview")?.description).toBe(
			"How many Features your team is actively working on compared to the Feature WIP limit.",
		);
	});

	it("words the scatterplot with the seeded terms and the outlier rule when no owner is given", () => {
		const description = getWidgetInfo("cycleScatter")?.description;

		expect(description).toContain(
			"Scatter plot of completed Work Items showing Cycle Time trends and outliers over time.",
		);
		expect(description).toBe(
			getWidgetInfo("cycleScatter", {
				kind: "portfolio",
				terms: {
					feature: "Feature",
					features: "Features",
					team: "Team",
					workItem: "Work Item",
					workItems: "Work Items",
					cycleTime: "Cycle Time",
				},
			})?.description,
		);
		expect(description?.length).toBeGreaterThan(100);
	});

	it("no two widgets share the same description", () => {
		const descriptions = Object.values(widgetInfoMetadata).map(
			(e: WidgetInfoEntry) => e.description,
		);
		const unique = new Set(descriptions);
		expect(unique.size).toBe(descriptions.length);
	});
});
