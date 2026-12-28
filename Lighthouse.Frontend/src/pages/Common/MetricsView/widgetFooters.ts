import type { IFlowEfficiencyInfo } from "../../../models/Metrics/FlowEfficiencyInfo";
import type { IWorkItem } from "../../../models/WorkItem";
import { computeFlowEfficiencyRag } from "./ragRulesOverview";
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

// A status is only honest once wait states are configured AND there is work in scope; in the two
// degraded states the widget shows an explanatory body instead, and emitting a footer here would
// paint a misleading colour on top of it.
export function computeFlowEfficiencyFooter(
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
