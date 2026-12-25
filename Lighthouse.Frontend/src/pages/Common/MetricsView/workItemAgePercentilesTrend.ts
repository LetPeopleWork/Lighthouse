import type { IPercentileValue } from "../../../models/PercentileValue";
import type { TrendDirection, TrendPayload } from "./trendTypes";

// Deliberately NOT "Work Item Age Percentiles": that is the chart card's own visible title, and a
// trend label repeating it verbatim puts the same string on screen twice. This names what is
// actually being trended — the highest configured percentile — rather than the widget.
const METRIC_LABEL = "Highest Work Item Age Percentile";

const formatAgeInDays = (days: number): string =>
	days === 1 ? "1 day" : `${days} days`;

const highestPercentileOf = (
	values: readonly IPercentileValue[],
): IPercentileValue | undefined =>
	values.reduce<IPercentileValue | undefined>(
		(highest, candidate) =>
			!highest || candidate.percentile > highest.percentile
				? candidate
				: highest,
		undefined,
	);

const trendDirectionOf = (
	current: number,
	previous: number,
): TrendDirection => {
	if (current > previous) {
		return "up";
	}
	if (current < previous) {
		return "down";
	}
	return "flat";
};

/**
 * Compares the highest configured percentile of the selected range with that of the range of equal
 * length before it. A range without percentiles gives nothing to compare with, so no trend is shown.
 */
export function computeWorkItemAgePercentilesTrend(
	current: readonly IPercentileValue[],
	previous: readonly IPercentileValue[],
): TrendPayload {
	const currentHighest = highestPercentileOf(current);
	const previousHighest = highestPercentileOf(previous);
	if (!currentHighest || !previousHighest) {
		return { direction: "none", metricLabel: METRIC_LABEL };
	}
	const { percentile } = currentHighest;

	const detailRows = current
		.filter((entry) => entry.percentile !== percentile)
		.map((entry) => ({
			label: `${entry.percentile}th percentile`,
			currentValue: formatAgeInDays(entry.value),
			previousValue: formatAgeInDays(
				previous.find((other) => other.percentile === entry.percentile)
					?.value ?? 0,
			),
		}));

	return {
		direction: trendDirectionOf(currentHighest.value, previousHighest.value),
		metricLabel: METRIC_LABEL,
		currentLabel: `${percentile}th percentile, selected range`,
		currentValue: formatAgeInDays(currentHighest.value),
		previousLabel: `${percentile}th percentile, previous range`,
		previousValue: formatAgeInDays(previousHighest.value),
		...(detailRows.length > 0 ? { detailRows } : {}),
	};
}
