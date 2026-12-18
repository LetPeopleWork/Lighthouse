// The widget documentation is split across one page per dashboard category, so
// each entry links to the page its widget actually lives on.
import { outlierRuleSentence } from "../../../utils/charts/outlierWording";

const DOCS_BASE = "https://docs.lighthouse.letpeople.work/metrics";
const FLOW_OVERVIEW = `${DOCS_BASE}/flow-overview.html`;
const FLOW_METRICS = `${DOCS_BASE}/flow-metrics.html`;
const PREDICTABILITY = `${DOCS_BASE}/predictability.html`;
const PORTFOLIO_FEATURES = `${DOCS_BASE}/portfolio-features.html`;

export interface WidgetStatusGuidance {
	readonly sustain: string;
	readonly observe: string;
	readonly act: string;
}

export interface WidgetInfoEntry {
	readonly description: string;
	readonly learnMoreUrl: string;
	// Optional: widgets without a RAG status indicator (e.g. snapshot metrics)
	// provide no status guidance and render only the description + Learn More.
	readonly statusGuidance?: WidgetStatusGuidance;
}

// What a reader sees when no owner supplies their own terms.
type Wording = Pick<WidgetInfoEntry, "description" | "statusGuidance">;

const seededTerms: WidgetInfoTerms = {
	feature: "Feature",
	features: "Features",
	team: "Team",
	workItem: "Work Item",
	workItems: "Work Items",
	cycleTime: "Cycle Time",
};

const whatTheSizeCounts = ({ feature, sizedBy }: WidgetInfoTerms): string =>
	sizedBy ? ` The size of a ${feature} is the number of its ${sizedBy}.` : "";

const itemSizeGuidance = ({
	feature,
	features,
}: WidgetInfoTerms): WidgetStatusGuidance => ({
	sustain: `All active ${features} are within the expected size range. No action needed.`,
	observe: `One or more active ${features} exceed the 70th percentile size. Consider splitting to deliver in smaller slices.`,
	act: `At least one active ${feature} exceeds the 85th percentile size. Look to split or close it as soon as possible.`,
});

// The widgets that speak of the owner's items, worded from the owner's terms so a renamed or deeper level reads in its own words.
const itemWordings: Record<string, (terms: WidgetInfoTerms) => Wording> = {
	featuresWorkedOnOverview: ({ feature, features }) => ({
		description: `How many ${features} your team is actively working on compared to the ${feature} WIP limit.`,
		statusGuidance: {
			sustain: `${feature} count exactly matches the ${feature} WIP limit.`,
			observe: `Fewer ${features} are being worked on than the ${feature} WIP limit.`,
			act: `No ${feature} WIP is configured, or the active ${feature} count exceeds the limit.`,
		},
	}),
	workDistribution: ({ feature, workItems }) => ({
		description: `Breakdown of ${workItems} by their parent ${feature} to see where effort is concentrated.`,
		statusGuidance: {
			sustain: `Work is spread within the ${feature} WIP limit and fewer than 20% of items are unlinked.`,
			observe: `Work is spread slightly above the ${feature} WIP limit (up to 120%), or unlinked items are below 20%.`,
			act: `20% or more items are unlinked, ${feature} WIP is not configured, or work is spread across more than 120% of the ${feature} WIP limit.`,
		},
	}),
	featureSize: (terms) => ({
		description: `${terms.feature} sizes on a scatter plot, filterable by state, to spot size/cycle-time correlations.${whatTheSizeCounts(terms)}`,
		statusGuidance: itemSizeGuidance(terms),
	}),
	featureSizePbc: (terms) => ({
		description: `Process Behaviour Chart for ${terms.feature} size, highlighting special-cause variation in ${terms.feature} scope.${whatTheSizeCounts(terms)}`,
		statusGuidance: {
			sustain:
				"A baseline is configured and no special-cause signals are detected.",
			observe: "A Moderate Change signal is detected (without Large Change).",
			act: "No baseline is configured, or a Large Change signal is detected.",
		},
	}),
	featureSizePercentiles: (terms) => ({
		description: `Size distribution percentiles for completed ${terms.features} with trend comparison to the previous period.${whatTheSizeCounts(terms)}`,
		statusGuidance: itemSizeGuidance(terms),
	}),
};

export const widgetInfoMetadata: Record<string, WidgetInfoEntry> = {
	wipOverview: {
		description:
			"Current number of items in progress and how they compare to your WIP limit.",
		learnMoreUrl: `${FLOW_OVERVIEW}#wip-overview`,
		statusGuidance: {
			sustain: "Current WIP exactly matches the System WIP Limit.",
			observe: "Current WIP is below the System WIP Limit.",
			act: "No System WIP Limit is configured, or current WIP exceeds the limit.",
		},
	},
	withinSle: {
		description:
			"The share of Work Items closed in the selected range that finished within the SLE days or less, with the count behind it and the target percentage. Higher is better: a share at or above the target means the SLE holds.",
		learnMoreUrl: `${FLOW_OVERVIEW}#within-sle`,
	},
	sleRisk: {
		description:
			"How many items in progress are at risk of missing the SLE. An item counts as at risk when the team's own history says it is 70% or more likely to take longer than the target.",
		learnMoreUrl: `${FLOW_METRICS}#sle-risk-column`,
		statusGuidance: {
			sustain: "No items are at risk of missing the target.",
			observe:
				"Some items are at risk, but fewer than the share the SLE already allows for.",
			act: "No SLE is configured, or the share at risk has reached what the SLE allows.",
		},
	},
	blockedOverview: {
		description:
			"Number of items currently blocked. The goal is always zero blocked items.",
		learnMoreUrl: `${FLOW_OVERVIEW}#blocked-overview`,
		statusGuidance: {
			sustain: "No items are blocked.",
			observe: "Exactly 1 item is blocked.",
			act: "No blocked indicators are configured, or 2 or more items are blocked.",
		},
	},
	staleOverview: {
		description:
			"Number of items that have been in their current state longer than the staleness threshold. Blocked items are excluded — they are counted as blocked, not stale. The goal is always zero stale items.",
		learnMoreUrl: `${FLOW_OVERVIEW}#stale-items-overview`,
		statusGuidance: {
			sustain: "No items are stale.",
			observe: "Exactly 1 item is stale.",
			act: "No staleness threshold is configured, or 2 or more items are stale.",
		},
	},
	flowEfficiency: {
		description:
			"The share of total time work spends actively progressing rather than waiting. Higher is better — it means less time lost in wait states.",
		learnMoreUrl: `${FLOW_OVERVIEW}#flow-efficiency`,
		statusGuidance: {
			sustain:
				"Flow efficiency is at or above 60%; active time clearly outweighs waiting time.",
			observe:
				"Flow efficiency is between 40% and 60%; watch which wait states hold work the longest.",
			act: "No wait states are configured, no work is in scope, or flow efficiency is below 40% — too much time is lost waiting.",
		},
	},
	featuresWorkedOnOverview: {
		...itemWordings.featuresWorkedOnOverview(seededTerms),
		learnMoreUrl: `${FLOW_OVERVIEW}#features-worked-on-overview`,
	},
	predictabilityScore: {
		description:
			"A score showing how close together your forecast percentiles are — higher means more predictable.",
		learnMoreUrl: `${PREDICTABILITY}#predictability-score`,
		statusGuidance: {
			sustain: "Score is above 60%, so forecasts are considered trustworthy.",
			observe:
				"Score is between 40% and 60%; investigate patterns that reduce stability.",
			act: "Score is below 40%, indicating highly variable throughput.",
		},
	},
	predictabilityScoreDetails: {
		description:
			"Detailed forecast distribution behind the predictability score.",
		learnMoreUrl: `${PREDICTABILITY}#predictability-score`,
		statusGuidance: {
			sustain: "Score is above 60%, so forecasts are considered trustworthy.",
			observe:
				"Score is between 40% and 60%; investigate patterns that reduce stability.",
			act: "Score is below 40%, indicating highly variable throughput.",
		},
	},
	percentiles: {
		description:
			"Cycle time percentiles for the selected date range, compared to your Service Level Expectation.",
		learnMoreUrl: `${FLOW_OVERVIEW}#cycle-time-percentiles`,
		statusGuidance: {
			sustain:
				"The percentage of items within SLE meets or exceeds the configured target percentile.",
			observe:
				"The percentage of items within SLE is below target by up to 20 percentage points.",
			act: "No SLE is configured, no closed items exist in range, or within-SLE performance is more than 20 percentage points below target.",
		},
	},
	workItemAgePercentiles: {
		description:
			"The 50th, 70th, 85th, and 95th percentiles of Work Item Age for the items that are currently in progress — a live snapshot of how long your in-progress work has been ageing right now.",
		learnMoreUrl: `${FLOW_OVERVIEW}#work-item-age-percentiles`,
		statusGuidance: {
			sustain:
				"Every in-progress item is younger than the SLE's day value, or nothing is in progress at all.",
			observe:
				"Exactly one item has passed the SLE's day value, or one or more sit exactly on it.",
			act: "No SLE is configured, or more than one in-progress item is older than the SLE's day value.",
		},
	},
	totalWorkItemAge: {
		description:
			"Sum of ages of all items currently in progress — a measure of your WIP inventory burden.",
		learnMoreUrl: `${FLOW_OVERVIEW}#total-work-item-age`,
		statusGuidance: {
			sustain:
				"Total age is within the reference value and not projected to exceed it tomorrow.",
			observe:
				"Total age is currently within the reference value, but tomorrow's projection would exceed it.",
			act: "System WIP Limit or SLE is not configured, or current total age already exceeds the reference value.",
		},
	},
	throughput: {
		description:
			"Daily count of completed items over the selected range, shown as a run chart.",
		learnMoreUrl: `${FLOW_METRICS}#throughput-run-chart`,
		statusGuidance: {
			sustain: "No extended zero-throughput runs are detected.",
			observe:
				"Exactly 1 run of 3 consecutive zero-throughput days is detected.",
			act: "2 or more runs of 3+ consecutive zero-throughput days are detected.",
		},
	},
	cycleScatter: {
		description:
			"Scatter plot of completed items showing cycle time trends and outliers over time.",
		learnMoreUrl: `${FLOW_METRICS}#cycle-time-scatterplot`,
		statusGuidance: {
			sustain:
				"The percentage of items exceeding SLE is within the expected threshold.",
			observe:
				"The percentage of items exceeding SLE is above the allowed threshold, but within 10 percentage points.",
			act: "No SLE is configured, or the percentage of items exceeding SLE is more than 10 percentage points above the allowed threshold.",
		},
	},
	workDistribution: {
		...itemWordings.workDistribution(seededTerms),
		learnMoreUrl: `${PORTFOLIO_FEATURES}#work-distribution`,
	},
	aging: {
		description:
			"In-progress items plotted by state and age to find items that may be stuck.",
		learnMoreUrl: `${FLOW_METRICS}#work-item-aging-chart`,
		statusGuidance: {
			sustain: "All in-progress items are within SLE and none are blocked.",
			observe:
				"Some items exceed SLE or at least one item is blocked, but not both together.",
			act: "No SLE or blocked indicators are configured, or too many items exceed SLE and at least one item is blocked.",
		},
	},
	loadBalanceMatrix: {
		description:
			"Matrix of current load and five-day projection using WIP and total work item age against baseline averages.",
		learnMoreUrl: `${FLOW_METRICS}#load-balance-matrix`,
		statusGuidance: {
			sustain:
				"Today point is above baseline WIP while total work item age is at or below baseline.",
			observe:
				"Today point is at or below baseline WIP while total work item age is at or below baseline. Consider starting more work.",
			act: "Baseline is missing, or today point is above baseline total work item age. Close ongoing work before starting new things.",
		},
	},
	wipOverTime: {
		description:
			"Historical trend of items in progress over the selected date range.",
		learnMoreUrl: `${FLOW_METRICS}#wip-over-time`,
		statusGuidance: {
			sustain:
				"WIP is exactly at the System WIP Limit on more than 50% of days.",
			observe:
				"WIP is mostly below the limit, or day distribution across above/at/below is uneven.",
			act: "No System WIP Limit is configured, or WIP exceeded the limit on more days than it was at or below it.",
		},
	},
	totalWorkItemAgeOverTime: {
		description:
			"Historical trend of the total age of all in-progress items over time.",
		learnMoreUrl: `${FLOW_METRICS}#total-work-item-age-over-time`,
		statusGuidance: {
			sustain:
				"Total age is stable (within ±10%) or remains 0 throughout the period.",
			observe:
				"Total age dropped by more than 10%; verify whether this reflects removals or a completion burst.",
			act: "Total age grew from 0 to a positive value, or increased by more than 10% over the period.",
		},
	},
	stacked: {
		description:
			"Simplified Cumulative Flow Diagram showing Doing and Done areas to reveal flow balance.",
		learnMoreUrl: `${FLOW_METRICS}#simplified-cumulative-flow-diagram-cfd`,
		statusGuidance: {
			sustain:
				"Started and closed are balanced (within 5% or an absolute difference below 2).",
			observe:
				"Closed significantly exceeds started, which may indicate process starvation.",
			act: "No System WIP Limit is configured, or started exceeds closed by more than 5%.",
		},
	},
	estimationVsCycleTime: {
		description:
			"Scatter plot comparing estimates to actual cycle time to validate estimation accuracy.",
		learnMoreUrl: `${PORTFOLIO_FEATURES}#estimation-vs-cycle-time`,
		statusGuidance: {
			sustain: "Spearman correlation is 0.6 or above.",
			observe: "Spearman correlation is between 0.3 and 0.6.",
			act: "Estimation is not configured, or Spearman correlation is below 0.3.",
		},
	},
	featureSize: {
		...itemWordings.featureSize(seededTerms),
		learnMoreUrl: `${PORTFOLIO_FEATURES}#feature-size`,
	},
	throughputPbc: {
		description:
			"Process Behaviour Chart for throughput — highlights special-cause variation in delivery rate.",
		learnMoreUrl: `${PREDICTABILITY}#throughput-process-behaviour-chart`,
		statusGuidance: {
			sustain:
				"A baseline is configured and no special-cause signals are detected.",
			observe: "A Moderate Change signal is detected (without Large Change).",
			act: "No baseline is configured, or a Large Change signal is detected.",
		},
	},
	wipPbc: {
		description:
			"Process Behaviour Chart for WIP — highlights special-cause variation in work in progress.",
		learnMoreUrl: `${PREDICTABILITY}#work-in-progress-process-behaviour-chart`,
		statusGuidance: {
			sustain:
				"A baseline is configured and no special-cause signals are detected.",
			observe: "A Moderate Change signal is detected (without Large Change).",
			act: "No baseline is configured, or a Large Change signal is detected.",
		},
	},
	totalWorkItemAgePbc: {
		description:
			"Process Behaviour Chart for total work item age — highlights special-cause variation in inventory age.",
		learnMoreUrl: `${PREDICTABILITY}#total-work-item-age-process-behaviour-chart`,
		statusGuidance: {
			sustain:
				"A baseline is configured and no special-cause signals are detected.",
			observe: "A Moderate Change signal is detected (without Large Change).",
			act: "No baseline is configured, or a Large Change signal is detected.",
		},
	},
	cycleTimePbc: {
		description:
			"Process Behaviour Chart for cycle time — highlights special-cause variation in delivery speed.",
		learnMoreUrl: `${PREDICTABILITY}#cycle-time-process-behaviour-chart`,
		statusGuidance: {
			sustain:
				"A baseline is configured and no special-cause signals are detected.",
			observe: "A Moderate Change signal is detected (without Large Change).",
			act: "No baseline is configured, or a Large Change signal is detected.",
		},
	},
	featureSizePbc: {
		...itemWordings.featureSizePbc(seededTerms),
		learnMoreUrl: `${PREDICTABILITY}#feature-size-process-behaviour-chart`,
	},
	arrivals: {
		description:
			"Daily count of items started (arrivals) over the selected range, shown as a run chart.",
		learnMoreUrl: `${FLOW_METRICS}#arrivals-run-chart`,
		statusGuidance: {
			sustain:
				"Arrivals are balanced with departures and no significant batching is detected.",
			observe:
				"Arrivals are balanced overall, but noticeable batching suggests work is starting in bursts rather than continuously.",
			act: "No System WIP Limit is configured, or arrivals materially exceed departures.",
		},
	},
	arrivalsPbc: {
		description:
			"Process Behaviour Chart for arrivals — highlights special-cause variation in intake rate.",
		learnMoreUrl: `${PREDICTABILITY}#arrivals-process-behaviour-chart`,
		statusGuidance: {
			sustain:
				"A baseline is configured and no special-cause signals are detected.",
			observe: "A Moderate Change signal is detected (without Large Change).",
			act: "No baseline is configured, or a Large Change signal is detected.",
		},
	},
	totalThroughput: {
		description:
			"Total number of items completed in the selected range with daily average and trend comparison.",
		learnMoreUrl: `${FLOW_OVERVIEW}#total-throughput`,
		statusGuidance: {
			sustain:
				"Throughput trend is stable or improving compared to the previous period.",
			observe:
				"Throughput shows a slight decline compared to the previous period.",
			act: "Throughput has significantly declined compared to the previous period.",
		},
	},
	totalArrivals: {
		description:
			"Total number of items started in the selected range with daily average and trend comparison.",
		learnMoreUrl: `${FLOW_OVERVIEW}#total-arrivals`,
		statusGuidance: {
			sustain: "Arrivals trend is stable compared to the previous period.",
			observe:
				"Arrivals show a slight increase compared to the previous period.",
			act: "Arrivals have significantly increased compared to the previous period.",
		},
	},
	featureSizePercentiles: {
		...itemWordings.featureSizePercentiles(seededTerms),
		learnMoreUrl: `${FLOW_OVERVIEW}#feature-size-percentiles`,
	},
	stateTimeCumulative: {
		description:
			"How much total time work spends in each workflow state, split into time from items that have since completed and time still accumulating on ongoing items. Every item that contributed time within the selected range is included — items completed in the range count their full time in each state, and items still in progress count the time accumulated so far. The chart reveals where work waits and where bottlenecks form.",
		learnMoreUrl: `${FLOW_METRICS}#cumulative-time-per-state`,
		statusGuidance: {
			sustain: "No single state holds 40% or more of the total time.",
			observe: "One state holds between 40% and 60% of the total time.",
			act: "One state holds more than 60% of the total time, or no time is in scope. Investigate the bottleneck or widen the filter.",
		},
	},
	blockedCountHistory: {
		description:
			"Daily blocked item count over the selected date range. Shows how the number of blocked items trends over time.",
		learnMoreUrl: `${FLOW_METRICS}#blocked-over-time`,
	},
	percentilesOverTime: {
		description:
			"The 50th, 70th, 85th, and 95th percentiles plotted as one point per day, so you can see how each percentile trends over time. Toggle between Cycle Time over the last 30, 60, or 90 days and the Work Item Age of the items in progress today.",
		learnMoreUrl: `${PREDICTABILITY}#percentiles-over-time`,
	},
	withinSleOverTime: {
		description:
			"The share of Work Items closed within the SLE, one point per day over the last 30, 60, or 90 days, against the target that was in force that day. A day with fewer than 5 closed Work Items has no point.",
		learnMoreUrl: `${PREDICTABILITY}#within-sle-over-time`,
	},
	pbcOverTime: {
		description:
			"The natural process limits of a Process Behaviour Chart plotted per recorded day: upper limit, average, and lower limit. Shows whether the limits themselves are widening, narrowing, or shifting over time.",
		learnMoreUrl: `${PREDICTABILITY}#pbc-over-time`,
	},
};

export interface WidgetInfoTerms {
	readonly feature: string;
	readonly features: string;
	readonly team: string;
	readonly workItems: string;
	readonly cycleTime: string;
	readonly workItem?: string;
	/** The items one level below the owner's items, which their size counts, where it is not the Work Items. */
	readonly sizedBy?: string | null;
}

export interface WidgetInfoOwner {
	readonly kind: "team" | "portfolio";
	readonly terms: WidgetInfoTerms;
}

const featureSizeGuidanceForTeam = ({
	feature,
	features,
	team,
	workItems,
}: WidgetInfoTerms): WidgetStatusGuidance => ({
	sustain: `All active ${features} are within the expected size range, counting only this ${team}'s ${workItems}. No action needed.`,
	observe: `One or more active ${features} exceed the 70th percentile size, counting only this ${team}'s ${workItems}. Consider splitting to deliver in smaller slices.`,
	act: `At least one active ${feature} exceeds the 85th percentile size, counting only this ${team}'s ${workItems}. Look to split or close it as soon as possible.`,
});

// A Team sees each Feature only through its own Work Items, so these widgets say so on a Team.
const teamWordings: Record<string, (terms: WidgetInfoTerms) => Wording> = {
	featureSize: (terms) => ({
		description: `${terms.feature} sizes, counting only this ${terms.team}'s ${terms.workItems}, on a scatter plot filterable by state, to spot size/cycle-time correlations.`,
		statusGuidance: featureSizeGuidanceForTeam(terms),
	}),
	featureSizePercentiles: (terms) => ({
		description: `Size distribution percentiles of this ${terms.team}'s ${terms.workItems} in completed ${terms.features}, with trend comparison to the previous period.`,
		statusGuidance: featureSizeGuidanceForTeam(terms),
	}),
};

// The outlier rule reads the same on a Team and on a Portfolio, so this widget is worded from terms for both.
const alwaysWorded: Record<string, (terms: WidgetInfoTerms) => string> = {
	cycleScatter: ({ workItem, workItems, cycleTime }) =>
		`Scatter plot of completed ${workItems} showing ${cycleTime} trends and outliers over time. ${outlierRuleSentence({ workItem: workItem ?? "item", workItems, cycleTime })}`,
};

export function getWidgetInfo(
	widgetKey: string,
	owner?: WidgetInfoOwner,
): WidgetInfoEntry | undefined {
	const entry = widgetInfoMetadata[widgetKey];
	if (!entry) {
		return undefined;
	}
	const terms = owner?.terms ?? seededTerms;
	const describeAlways = alwaysWorded[widgetKey];
	const wordItems = itemWordings[widgetKey];
	const wordForTeam =
		owner?.kind === "team" ? teamWordings[widgetKey] : undefined;
	return {
		...entry,
		...(describeAlways ? { description: describeAlways(terms) } : {}),
		...(wordItems ? wordItems(terms) : {}),
		...(wordForTeam ? wordForTeam(terms) : {}),
	};
}
