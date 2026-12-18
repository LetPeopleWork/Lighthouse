import {
	type MetricsFetchKey,
	metricsFetchKeys,
} from "../../../hooks/metricsFetchKeys";
export type CategoryKey =
	| "flow-overview"
	| "flow-metrics"
	| "predictability"
	| "portfolio";

export type CategoryDefinition = {
	readonly key: CategoryKey;
	readonly displayName: string;
	readonly icon: string;
	readonly hoverText: string;
};

export type WidgetPlacement = {
	readonly widgetKey: string;
	readonly size: "small" | "medium" | "large" | "xlarge";
	readonly ownerFilter?: "portfolio-only" | "team-only";
};

export type TrendPolicy = "snapshot-compare" | "previous-period" | "none";

const categories: readonly CategoryDefinition[] = [
	{
		key: "flow-overview",
		displayName: "Flow Overview",
		icon: "Dashboard",
		hoverText: "How is my flow performing right now?",
	},
	{
		key: "flow-metrics",
		displayName: "Flow Metrics",
		icon: "ShowChart",
		hoverText: "Detailed flow metrics and trends over time",
	},
	{
		key: "predictability",
		displayName: "Predictability",
		icon: "Insights",
		hoverText: "How predictable is our delivery process?",
	},
	{
		key: "portfolio",
		// Shown as the unit's items in its own words; this name stands in where no words are at hand.
		displayName: "Features",
		icon: "AccountTree",
		hoverText: "How are the {items} tracking?",
	},
];

const categoryWidgets: Record<CategoryKey, readonly WidgetPlacement[]> = {
	"flow-overview": [
		{ widgetKey: "wipOverview", size: "small" },
		// Beside the WIP count it was split out of. It was a subtitle on that card, and putting its
		// replacement anywhere else would hide what the two numbers have to do with each other.
		//
		// Team-only: the risk is measured against a team's published target, and a portfolio has no
		// target for an item to be at risk of missing. Without this the widget would appear on both,
		// because the category is shared.
		{ widgetKey: "sleRisk", size: "small", ownerFilter: "team-only" },
		{ widgetKey: "blockedOverview", size: "small" },
		{ widgetKey: "staleOverview", size: "small" },
		{
			widgetKey: "featuresWorkedOnOverview",
			size: "small",
			ownerFilter: "team-only",
		},
		{ widgetKey: "totalWorkItemAge", size: "small" },
		{ widgetKey: "flowEfficiency", size: "small" },
		{ widgetKey: "predictabilityScore", size: "small" },
		{ widgetKey: "withinSle", size: "small" },
		{ widgetKey: "percentiles", size: "small" },
		{ widgetKey: "workItemAgePercentiles", size: "small" },
		{ widgetKey: "totalThroughput", size: "small" },
		{ widgetKey: "totalArrivals", size: "small" },
		{ widgetKey: "featureSizePercentiles", size: "small" },
	],
	"flow-metrics": [
		{ widgetKey: "cycleScatter", size: "large" },
		{ widgetKey: "aging", size: "large" },
		{ widgetKey: "throughput", size: "large" },
		{ widgetKey: "wipOverTime", size: "large" },
		{ widgetKey: "totalWorkItemAgeOverTime", size: "large" },
		{ widgetKey: "arrivals", size: "large" },
		{ widgetKey: "stacked", size: "large" },
		{ widgetKey: "loadBalanceMatrix", size: "large" },
		{ widgetKey: "stateTimeCumulative", size: "large" },
		{ widgetKey: "blockedCountHistory", size: "large" },
	],
	predictability: [
		{ widgetKey: "predictabilityScoreDetails", size: "large" },
		{ widgetKey: "percentilesOverTime", size: "large" },
		{ widgetKey: "withinSleOverTime", size: "large" },
		{ widgetKey: "pbcOverTime", size: "large" },
		{ widgetKey: "throughputPbc", size: "large" },
		{ widgetKey: "arrivalsPbc", size: "large" },
		{ widgetKey: "wipPbc", size: "large" },
		{ widgetKey: "totalWorkItemAgePbc", size: "large" },
		{ widgetKey: "cycleTimePbc", size: "large" },
		{
			widgetKey: "featureSizePbc",
			size: "large",
			ownerFilter: "portfolio-only",
		},
	],
	portfolio: [
		{ widgetKey: "workDistribution", size: "large" },
		{ widgetKey: "featureSize", size: "large" },
		{ widgetKey: "estimationVsCycleTime", size: "large" },
	],
};

const trendPolicies: Record<string, TrendPolicy> = {
	wipOverview: "snapshot-compare",
	featuresWorkedOnOverview: "snapshot-compare",
	totalWorkItemAge: "snapshot-compare",
	predictabilityScore: "previous-period",
	predictabilityScoreDetails: "none",
	percentilesOverTime: "none",
	// Already a trend, like Percentiles Over Time.
	withinSleOverTime: "none",
	// Already a trend — a previous-period arrow on top of it would be nonsense.
	pbcOverTime: "none",
	totalThroughput: "previous-period",
	totalArrivals: "previous-period",
	percentiles: "previous-period",
	withinSle: "previous-period",
	workItemAgePercentiles: "previous-period",
	featureSizePercentiles: "previous-period",
	cycleScatter: "none",
	throughput: "none",
	arrivals: "none",
	wipOverTime: "none",
	totalWorkItemAgeOverTime: "none",
	loadBalanceMatrix: "none",
	workDistribution: "none",
	featureSize: "none",
	aging: "none",
	blockedOverview: "previous-period",
	// The risk is a claim about today, read against a window that ends today. A previous-period
	// arrow would compare it with a count whose ages were all as-of some other day, which is a
	// different question wearing the same shape.
	sleRisk: "none",
	staleOverview: "none",
	flowEfficiency: "none",
	throughputPbc: "none",
	arrivalsPbc: "none",
	wipPbc: "none",
	totalWorkItemAgePbc: "none",
	cycleTimePbc: "none",
	featureSizePbc: "none",
	stacked: "none",
	estimationVsCycleTime: "none",
	stateTimeCumulative: "none",
	blockedCountHistory: "none",
};

const DEFAULT_CATEGORY: CategoryKey = "flow-overview";

export function getCategories(): readonly CategoryDefinition[] {
	return categories;
}

export function getDefaultCategoryKey(): CategoryKey {
	return DEFAULT_CATEGORY;
}

export function getWidgetsForCategory(
	categoryKey: CategoryKey,
	ownerType: "team" | "portfolio",
): readonly WidgetPlacement[] {
	const widgets = categoryWidgets[categoryKey];
	return widgets.filter((w) => {
		if (w.ownerFilter === "portfolio-only" && ownerType !== "portfolio") {
			return false;
		}
		if (w.ownerFilter === "team-only" && ownerType !== "team") {
			return false;
		}
		return true;
	});
}

export function getTrendPolicy(widgetKey: string): TrendPolicy {
	return trendPolicies[widgetKey] ?? "none";
}

/**
 * Every process-behaviour-chart node is handed `workItemLookup`, which is built from throughput +
 * WIP-over-time + cycle-time + in-progress items, so a PBC widget cannot name its drill-through
 * points without them. Keeping those names was a deliberate choice: opening Predictability saves
 * few requests because of it, and the saving that matters is on the default Flow Overview view.
 * Do not trim these.
 *
 * Feature sizes are not on this list. A Portfolio's lookup also takes its Features, and gets
 * them through `featureSizePbc`'s own `featureSizeData` entry. A Team's lookup never takes
 * Features, because its Work Items and Features are numbered separately and would collide on id.
 */
const workItemLookupSources: readonly MetricsFetchKey[] = [
	"throughput",
	"wipOverTime",
	"cycleTimeData",
	"inProgressItems",
];

/**
 * What a widget needs to render *completely* — body AND RAG footer AND trend AND view-data.
 *
 * The footer/trend/view-data entries are the load-bearing ones: several Flow Overview chips are
 * computed in `BaseMetricsView` from data whose primary consumer sits in another category.
 * Omitting one blanks a chip or empties a drill-in table on the default view,
 * which is why `categoryMetadata.test.ts` asserts every widget in every category has an entry.
 *
 * An empty entry is legitimate only for a widget that owns its own fetch lifecycle
 * (`percentilesOverTime`, `pbcOverTime`, `withinSleOverTime`); the test pins that exception list.
 */
const widgetFetchRequirements: Record<string, readonly MetricsFetchKey[]> = {
	// --- flow-overview ---------------------------------------------------------------------
	// The card says how many of these are at risk, and its View Data dialog lists them with the
	// risk column.
	wipOverview: ["inProgressItems", "wipOverviewInfo", "sleRisk"],
	sleRisk: ["inProgressItems", "sleRisk"],
	// trend: computeBlockedTrend(blockedCountHistory)
	blockedOverview: ["blockedItems", "blockedCountHistory"],
	// staleItems is derived from inProgressItems
	staleOverview: ["inProgressItems"],
	// body + view-data come from the featuresInProgress prop, not from useMetricsData
	featuresWorkedOnOverview: ["featuresWorkedOnInfo"],
	// RAG reads totalWorkItemAge and currentWip
	totalWorkItemAge: [
		"totalWorkItemAge",
		"inProgressItems",
		"totalWorkItemAgeInfo",
	],
	flowEfficiency: ["flowEfficiency"],
	predictabilityScore: ["predictability", "predictabilityScoreInfo"],
	// RAG needs the raw cycle times; ICycleTimePercentilesInfo carries none
	percentiles: [
		"cycleTimePercentiles",
		"cycleTimeData",
		"cycleTimePercentilesInfo",
	],
	// The share comes from the server. The closed items behind View Data are fetched for the
	// Cycle Time Percentiles widget beside it, so the frame waits for the share alone.
	withinSle: ["withinSleInfo"],
	// RAG reads agingItems, derived from inProgressItems
	workItemAgePercentiles: ["workItemAgePercentiles", "inProgressItems"],
	// RAG reads startedTotal/closedTotal, sourced from throughput and arrivals
	totalThroughput: ["throughputInfo", "throughput", "arrivals"],
	totalArrivals: ["arrivalsInfo", "arrivals", "throughput"],
	// RAG needs sizePercentileValues + active feature sizes
	featureSizePercentiles: ["featureSizePercentilesInfo", "featureSizeData"],

	// --- flow-metrics ----------------------------------------------------------------------
	cycleScatter: ["cycleTimeData", "cycleTimePercentiles", "blackoutPeriods"],
	aging: [
		"inProgressItems",
		"cycleTimePercentiles",
		"ageInStatePercentiles",
		"workItemAgePercentiles",
		// The View Data dialog behind this widget carries the risk column
		"sleRisk",
	],
	throughput: ["throughput"],
	wipOverTime: ["wipOverTime"],
	// RAG reads the total-age PBC's first and last points
	totalWorkItemAgeOverTime: ["wipOverTime", "pbcCore"],
	arrivals: ["arrivals", "throughput"],
	stacked: ["throughput", "arrivals", "wipOverTime"],
	// deriveLoadBalanceMatrixData reads WIP + total age + both core PBCs
	loadBalanceMatrix: ["inProgressItems", "totalWorkItemAge", "pbcCore"],
	stateTimeCumulative: [
		"cumulativeStateTime",
		"cumulativeStateTimeSelection",
		"cumulativeStateTimeScope",
	],
	// footer is the max blocked age, read off the blocked items
	blockedCountHistory: ["blockedCountHistory", "blockedItems"],

	// --- predictability --------------------------------------------------------------------
	predictabilityScoreDetails: ["predictability"],
	// Both fetch lazily inside themselves and read nothing from useMetricsData.
	percentilesOverTime: [],
	pbcOverTime: [],
	withinSleOverTime: [],
	throughputPbc: ["throughputPbc", ...workItemLookupSources],
	arrivalsPbc: ["pbcCharts", "arrivals", ...workItemLookupSources],
	cycleTimePbc: ["pbcCharts", ...workItemLookupSources],
	wipPbc: ["pbcCore", ...workItemLookupSources],
	totalWorkItemAgePbc: ["pbcCore", ...workItemLookupSources],
	featureSizePbc: [
		"featureSizePbc",
		"featureSizeData",
		...workItemLookupSources,
	],

	// --- portfolio -------------------------------------------------------------------------
	workDistribution: ["cycleTimeData", "inProgressItems"],
	featureSize: ["featureSizeData", "featureSizeEstimation"],
	// view-data resolves dataPoints through workItemLookup
	estimationVsCycleTime: ["estimationVsCycleTime", ...workItemLookupSources],
};

export function getMetricsFetchKeys(): readonly MetricsFetchKey[] {
	return metricsFetchKeys;
}

export function getFetchRequirementsForWidget(
	widgetKey: string,
): readonly MetricsFetchKey[] | undefined {
	return widgetFetchRequirements[widgetKey];
}

// A Feature's size process behaviour chart and its size estimate are configured on a Portfolio,
// so a Team never has them to give, even where a widget it shares with a Portfolio would use them.
const portfolioOnlyFetchKeys: ReadonlySet<MetricsFetchKey> = new Set([
	"featureSizePbc",
	"featureSizeEstimation",
]);

export function getFetchKeysForCategories(
	categoryKeys: readonly CategoryKey[],
	ownerType: "team" | "portfolio",
): ReadonlySet<MetricsFetchKey> {
	const fetchKeys = new Set<MetricsFetchKey>();
	for (const categoryKey of categoryKeys) {
		for (const widget of getWidgetsForCategory(categoryKey, ownerType)) {
			for (const fetchKey of widgetFetchRequirements[widget.widgetKey] ?? []) {
				if (ownerType === "team" && portfolioOnlyFetchKeys.has(fetchKey)) {
					continue;
				}
				fetchKeys.add(fetchKey);
			}
		}
	}
	return fetchKeys;
}

/** The hover of a category, naming the unit's items in its own words where it speaks of them. */
export function categoryHoverText(
	category: CategoryDefinition,
	items: string,
): string {
	return category.hoverText.replace("{items}", items);
}
