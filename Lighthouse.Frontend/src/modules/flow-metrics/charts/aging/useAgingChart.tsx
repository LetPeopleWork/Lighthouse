import WorkItemAgingChart from "../../../../components/Common/Charts/WorkItemAgingChart";
import { dayOf } from "../../../../hooks/useMetricsQuery";
import type { ISleRisk } from "../../../../models/Metrics/SleRisk";
import type { IPercentileValue } from "../../../../models/PercentileValue";
import type { IPerStatePercentileValues } from "../../../../models/PerStatePercentileValues";
import { computeWorkItemAgeChartRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import {
	ageBandColumnDescription,
	ageBandColumnHeaderName,
	buildAgeBandColumnDescriptor,
} from "../../../../utils/charts/paceBands";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import { inFlightItemsOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";

export const agingChartReads = [itemsInProgressRead] as const;

/** What the aging chart weighs the items against, which the Metrics tab gets elsewhere. */
export type AgingLines = {
	/** Whether the unit says when an item counts as blocked. Only the tab knows, so elsewhere the chart is not rated. */
	readonly hasBlockedConfig?: boolean;
	readonly sleRiskValues?: ISleRisk[];
	readonly percentileValues?: IPercentileValue[];
	readonly perStatePercentileValues?: IPerStatePercentileValues[];
	readonly workItemAgePercentilesValues?: IPercentileValue[];
};

export function useAgingChart(
	unit: ChartUnit,
	range: DayRange,
	{
		sleRiskValues = [],
		percentileValues = [],
		perStatePercentileValues = [],
		workItemAgePercentilesValues = [],
		hasBlockedConfig,
	}: AgingLines = {},
): ChartView {
	const terms = useRagTerms();
	const { answer, progress } = useMetricRead(itemsInProgressRead, unit, range);
	const doingStates = [...(unit.doingStates ?? [])];
	// The items are a snapshot of the last day, so time in a state is measured up to that day too.
	const lastDay = dayOf(range.to);

	return {
		status: fetchKeyStateOf([progress], true).status,
		hasContentToDim: answer !== null,
		body: answer && (
			<WorkItemAgingChart
				inProgressItems={answer}
				sleRiskValues={sleRiskValues}
				percentileValues={percentileValues}
				serviceLevelExpectation={unit.sle ?? null}
				sleRangeInDays={unit.sleRangeInDays}
				doingStates={doingStates}
				perStatePercentileValues={perStatePercentileValues}
				workItemAgePercentileValues={workItemAgePercentilesValues}
				now={lastDay}
				ownerKind={ownerKindOf(unit)}
			/>
		),
		header:
			hasBlockedConfig === undefined
				? undefined
				: computeWorkItemAgeChartRag(
						unit.sle ?? null,
						hasBlockedConfig,
						(answer ?? []).map((item) => ({
							workItemAge: item.workItemAge,
							isBlocked: item.isBlocked,
							isStale: item.isStale === true,
						})),
						terms,
					),
		viewData: {
			...inFlightItemsOf(unit, answer, sleRiskValues, terms),
			title: `${terms.workItems} in Progress`,
			context: "aging",
			ageBandColumn: buildAgeBandColumnDescriptor({
				perStatePercentileValues,
				doingStates,
				headerName: ageBandColumnHeaderName(terms.workItemAge),
				description: ageBandColumnDescription(terms.workItems),
			}),
		},
	};
}
