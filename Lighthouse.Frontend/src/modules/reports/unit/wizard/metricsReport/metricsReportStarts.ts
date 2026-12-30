import type { ListSettings } from "../../metricsReport/itemList";
import type { StoredChartSettings } from "../../metricsReport/reportChartSettings";
import type { ReportStart } from "../reportTypeDefinition";
import type { SectionsContext } from "../sections/reportTypeSections";
import {
	type MetricsReportDraft,
	newMetricsReportDraft,
	withChart,
	withSection,
} from "./metricsReportDraft";

interface PlannedChart {
	readonly chart: string;
	readonly settings?: StoredChartSettings;
	/** A section that shows its list only, where the level has one to show. */
	readonly listOnly?: boolean;
	readonly list?: (columns: readonly string[]) => ListSettings;
}

const PERCENTILES = [50, 85];
const MOST_AT_RISK = 5;

const among = (offered: readonly string[], wanted: readonly string[]) =>
	wanted.filter((column) => offered.includes(column));

// SLE risk exists on the lowest level only; above it the age says which items are most at risk.
const mostAtRisk = (offered: readonly string[]): ListSettings => {
	const columns = among(offered, ["name", "state", "workItemAge", "sleRisk"]);
	return {
		columns,
		orderBy: columns.includes("sleRisk") ? "sleRisk" : "workItemAge",
		descending: true,
		first: MOST_AT_RISK,
	};
};

const longestBlocked = (offered: readonly string[]): ListSettings => {
	const columns = among(offered, ["name", "blockedSince"]);
	return {
		columns,
		orderBy: columns.includes("blockedSince") ? "blockedSince" : "name",
		descending: false,
	};
};

const sleLineAndPercentiles: StoredChartSettings = {
	sleLine: true,
	percentileLines: PERCENTILES,
};

const daily: readonly PlannedChart[] = [
	{
		chart: "work-item-aging",
		settings: sleLineAndPercentiles,
		list: mostAtRisk,
	},
	{ chart: "blocked-over-time", listOnly: true, list: longestBlocked },
	{ chart: "work-in-progress-over-time", settings: { wipLimitLine: true } },
	{ chart: "throughput" },
];

const predictable: readonly PlannedChart[] = [
	{ chart: "cycle-time-scatterplot", settings: sleLineAndPercentiles },
	{ chart: "within-sle-over-time", settings: { horizonDays: 30 } },
	{ chart: "throughput-process-behaviour" },
	{ chart: "cycle-time-process-behaviour" },
	{ chart: "predictability-score" },
];

const howAreWeDoing: readonly PlannedChart[] = [
	{ chart: "throughput" },
	{ chart: "arrivals" },
	{
		chart: "cycle-time-scatterplot",
		settings: { percentileLines: PERCENTILES },
	},
	{ chart: "time-per-state" },
	{ chart: "total-work-item-age-over-time" },
	{ chart: "work-distribution" },
	{ chart: "feature-size-process-behaviour" },
];

/** The planned charts the level offers, each with the settings and columns it offers. */
const filledWith = (
	planned: readonly PlannedChart[],
	{ templates }: SectionsContext,
	name: string,
	daysBack: string,
): MetricsReportDraft => {
	const offered =
		templates.templates.find(({ templateKey }) => templateKey === "metrics")
			?.charts ?? [];

	return planned.reduce<MetricsReportDraft>(
		(draft, { chart, settings = {}, listOnly, list }) => {
			const onLevel = offered.find(({ key }) => key === chart);
			if (onLevel === undefined) return draft;
			const added = withChart(draft, chart);
			const itsList = onLevel.columns?.length
				? list?.(onLevel.columns)
				: undefined;
			return withSection(added, added.sections.at(-1)?.id ?? "", {
				settings: Object.fromEntries(
					Object.entries(settings).filter(([setting]) =>
						onLevel.settings.includes(setting),
					),
				),
				...(itsList && { list: itsList, showChart: !listOnly }),
			});
		},
		{ ...newMetricsReportDraft(), name, daysBack },
	);
};

const startOf = (
	key: string,
	name: string,
	daysBack: string,
	planned: readonly PlannedChart[],
): ReportStart<MetricsReportDraft> => ({
	key,
	name,
	draft: (context) => filledWith(planned, context, name, daysBack),
});

export const metricsReportStarts: readonly ReportStart<MetricsReportDraft>[] = [
	startOf("daily", "Daily", "30", daily),
	startOf("predictable", "Are we predictable?", "90", predictable),
	startOf("doing", "How are we doing?", "90", howAreWeDoing),
];
