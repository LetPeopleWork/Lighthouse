/** One key per request `useMetricsData` makes only for the widgets that need it. */
export const metricsFetchKeys = [
	"inProgressItems",
	"sleRisk",
	"featuresWorkedOnInfo",
] as const;

export type MetricsFetchKey = (typeof metricsFetchKeys)[number];
