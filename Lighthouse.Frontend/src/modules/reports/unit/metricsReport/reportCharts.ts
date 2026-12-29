import { type LargeChartKey, largeChartsOf } from "../../../flow-metrics";
import type { IMetricsReportContent } from "../../models/metricsReport";
import type { ReportOwnerRole } from "../../models/Report";

/** What a stored report calls each chart. A name is kept for good: stored reports hold it. */
const storedNames: Record<LargeChartKey, string> = {
	cycleScatter: "cycle-time-scatterplot",
	aging: "work-item-aging",
	throughput: "throughput",
	wipOverTime: "work-in-progress-over-time",
	totalWorkItemAgeOverTime: "total-work-item-age-over-time",
	arrivals: "arrivals",
	stacked: "cumulative-flow",
	loadBalanceMatrix: "load-balance-matrix",
	stateTimeCumulative: "time-per-state",
	blockedCountHistory: "blocked-over-time",
	predictabilityScoreDetails: "predictability-score",
	percentilesOverTime: "percentiles-over-time",
	withinSleOverTime: "within-sle-over-time",
	pbcOverTime: "process-behaviour-over-time",
	throughputPbc: "throughput-process-behaviour",
	arrivalsPbc: "arrivals-process-behaviour",
	wipPbc: "work-in-progress-process-behaviour",
	totalWorkItemAgePbc: "total-work-item-age-process-behaviour",
	cycleTimePbc: "cycle-time-process-behaviour",
	featureSizePbc: "feature-size-process-behaviour",
	workDistribution: "work-distribution",
	featureSize: "feature-size",
	estimationVsCycleTime: "estimation-vs-cycle-time",
};

const chartsByName = new Map(
	(Object.keys(storedNames) as LargeChartKey[]).map((chart) => [
		storedNames[chart],
		chart,
	]),
);

/** The names of the charts this version can draw in a report of a unit on such a level. */
export const chartNamesOn = (role: ReportOwnerRole): readonly string[] =>
	largeChartsOf(role).map((chart) => storedNames[chart]);

/** The chart a stored name stands for, or undefined for one only a later version knows. */
export const chartNamed = (name: string): LargeChartKey | undefined =>
	chartsByName.get(name);

/** The sections of a report this version can draw, in the report's order. */
export const drawnSectionsOf = ({
	sections,
}: Pick<IMetricsReportContent, "sections">): {
	id: string;
	chart: LargeChartKey;
	section: IMetricsReportContent["sections"][number];
}[] =>
	sections.flatMap((section) => {
		const chart = chartNamed(section.chart);
		return chart === undefined ? [] : [{ id: section.id, chart, section }];
	});

/** Said where a report shows nothing, because every section of it is of a later version. */
export const NOTHING_KNOWN =
	"This version can show none of the sections of this report.";
