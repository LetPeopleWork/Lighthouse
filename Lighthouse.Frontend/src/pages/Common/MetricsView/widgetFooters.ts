import type { ICumulativeStateTimeResponse } from "../../../models/Metrics/CumulativeStateTime";
import type { IFlowEfficiencyInfo } from "../../../models/Metrics/FlowEfficiencyInfo";
import type { IPercentileValue } from "../../../models/PercentileValue";
import type { IWorkItem } from "../../../models/WorkItem";
import { computeBlockedMaxAgeRag } from "./blockedMaxAgeRag";
import {
	computeBlockedOverviewRag,
	computeFeaturesWorkedOnRag,
	computeFlowEfficiencyRag,
} from "./ragRulesOverview";
import {
	computeCumulativeStateTimeRag,
	computeSleRiskRag,
} from "./ragRulesTimeAndAge";
import {
	computeEstimationVsCycleTimeRag,
	computeFeatureSizeRag,
	computeWorkDistributionRag,
} from "./ragRulesVolumeAndFlow";
import type { RagTerms } from "./ragTypes";

type RagFooter = {
	readonly ragStatus: "red" | "amber" | "green" | "none";
	readonly tipText: string;
};

const MS_PER_DAY = 1000 * 60 * 60 * 24;

/**
 * Maximum, across the blocked items, of (now - blockedSince) in whole days. Items with no
 * established blockedSince baseline are excluded. Returns null when no blocked item has a baseline.
 */
export function computeMaxBlockedAgeDays(
	blockedItems: readonly IWorkItem[],
	now: number,
): number | null {
	let max: number | null = null;
	for (const item of blockedItems) {
		if (!item.blockedSince) continue;
		const since = new Date(item.blockedSince).getTime();
		if (Number.isNaN(since)) continue;
		// biome-ignore lint/plugin/no-day-count-from-milliseconds: how long an item has been blocked is an elapsed time in whole 24-hour periods, not a count of calendar days
		const days = Math.floor((now - since) / MS_PER_DAY);
		if (max === null || days > max) {
			max = days;
		}
	}
	return max;
}

type RagInputs = {
	readonly blockedCount: number;
	readonly maxBlockedAgeDays: number | null;
	readonly blockedStalenessThresholdDays: number;
	readonly hasBlockedConfig: boolean;
	readonly featuresWorkedOnTotal: number | undefined;
	readonly featureWip: number | undefined;
	readonly sle: IPercentileValue | null;
	readonly currentWip: number;
	/** How much of `currentWip` the risk answers put at seventy percent or worse. */
	readonly atRiskCount: number;
	readonly unlinkedCount: number;
	readonly workDistTotalCount: number;
	readonly distributionRate: number;
	readonly sizePercentileValues: IPercentileValue[];
	readonly featureSizes: ReadonlyArray<number>;
	readonly estimationStatus: string;
	readonly estimationDataPoints: ReadonlyArray<{
		estimate: number;
		cycleTime: number;
	}>;
	readonly cumulativeStateTime: ICumulativeStateTimeResponse | null;
	readonly flowEfficiencyInfo: IFlowEfficiencyInfo | null;
	readonly terms: RagTerms;
};

// A status is only honest once wait states are configured AND there is work in scope; in the two
// degraded states the widget shows an explanatory body instead, and emitting a footer here would
// paint a misleading colour on top of it.
function computeFlowEfficiencyFooter(
	info: IFlowEfficiencyInfo | null,
	terms: RagTerms,
): RagFooter | undefined {
	if (info === null) {
		return undefined;
	}

	// Unconfigured is a red state, mirroring the no-SLE branch of computeCycleTimePercentilesRag:
	// the user has not told us what to measure, so we ask for the setting rather than going quiet.
	// Kept here rather than inside computeFlowEfficiencyRag so that rule's bands stay untouched.
	if (!info.isConfigured) {
		return {
			ragStatus: "red",
			tipText: "Define wait states in settings to measure flow efficiency.",
		};
	}

	// No data in scope is a different problem — nothing to measure, as opposed to nothing
	// configured — so it stays colourless rather than borrowing a status it has not earned.
	if (!info.hasDataInScope) {
		return undefined;
	}

	return computeFlowEfficiencyRag(info.efficiencyPercent, terms);
}

export function buildWidgetFooters(
	inputs: RagInputs,
): Record<string, RagFooter | undefined> {
	return {
		blockedOverview: computeBlockedOverviewRag(
			inputs.blockedCount,
			inputs.hasBlockedConfig,
			inputs.terms,
		),
		sleRisk: computeSleRiskRag(
			inputs.atRiskCount,
			inputs.currentWip,
			inputs.sle,
			inputs.terms,
		),
		blockedCountHistory: computeBlockedMaxAgeRag(
			inputs.maxBlockedAgeDays,
			inputs.blockedStalenessThresholdDays,
			inputs.terms,
		),
		featuresWorkedOnOverview:
			inputs.featuresWorkedOnTotal === undefined
				? undefined
				: computeFeaturesWorkedOnRag(
						inputs.featuresWorkedOnTotal,
						inputs.featureWip,
						inputs.terms,
					),
		workDistribution: computeWorkDistributionRag(
			inputs.unlinkedCount,
			inputs.workDistTotalCount,
			inputs.featureWip,
			inputs.distributionRate,
			inputs.terms,
		),
		featureSize: computeFeatureSizeRag(
			inputs.sizePercentileValues,
			inputs.featureSizes,
			inputs.terms,
		),
		estimationVsCycleTime: computeEstimationVsCycleTimeRag(
			inputs.estimationStatus,
			inputs.estimationDataPoints,
			inputs.terms,
		),
		featureSizePercentiles: computeFeatureSizeRag(
			inputs.sizePercentileValues,
			inputs.featureSizes,
			inputs.terms,
		),
		stateTimeCumulative: computeCumulativeStateTimeRag(
			inputs.cumulativeStateTime?.states ?? [],
			inputs.terms,
		),
		flowEfficiency: computeFlowEfficiencyFooter(
			inputs.flowEfficiencyInfo,
			inputs.terms,
		),
	};
}
