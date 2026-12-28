/**
 * One key per gated fetch group in `useMetricsData`. Keys that name a group rather than a single
 * call, such as `featureSizeData` (size percentiles + all features), are the ones whose calls share
 * both a consumer set and a window, so gating them apart would buy nothing.
 */
export const metricsFetchKeys = [
	"throughput",
	"inProgressItems",
	"blockedItems",
	"wipOverTime",
	"cycleTimeData",
	"sleRisk",
	"cumulativeStateTime",
	"cumulativeStateTimeSelection",
	"cumulativeStateTimeScope",
	"flowEfficiency",
	"featureSizeData",
	"featureSizeEstimation",
	"featureSizePercentilesInfo",
	"estimationVsCycleTime",
	"blockedCountHistory",
	"featuresWorkedOnInfo",
] as const;

export type MetricsFetchKey = (typeof metricsFetchKeys)[number];
