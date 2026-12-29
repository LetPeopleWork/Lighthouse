import WorkItemAgingChart from "../../../../components/Common/Charts/WorkItemAgingChart";
import { dayOf } from "../../../../hooks/metricsQuery";
import { computeWorkItemAgeChartRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import {
	combineWidgetStatuses,
	queriesStateOf,
} from "../../../../pages/Common/MetricsView/widgetStatus";
import {
	ageBandColumnDescription,
	ageBandColumnHeaderName,
	buildAgeBandColumnDescriptor,
} from "../../../../utils/charts/paceBands";
import { ageInStateRead } from "../../reads/ageInStateRead";
import { cycleTimePercentilesRead } from "../../reads/cycleTimePercentilesRead";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import {
	earlierWorkItemAgePercentilesRead,
	workItemAgePercentilesRead,
} from "../../reads/workItemAgePercentilesRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import { inFlightItemsOf } from "../itemLists";
import { useSleRiskOfItems, withSleRiskOf } from "../sleRisk/sleRiskOfUnit";
import type { ChartView } from "../standAloneChart";

const itemReads = [
	itemsInProgressRead,
	cycleTimePercentilesRead(),
	ageInStateRead,
	workItemAgePercentilesRead,
	// Not drawn here; the tile of the same percentiles compares with it, and finds it when the reader gets there.
	earlierWorkItemAgePercentilesRead,
] as const;

export const agingChartReads = (unit: ChartUnit) =>
	withSleRiskOf(unit, itemReads);

/** What the aging chart weighs the items against, which the Metrics tab gets elsewhere. */
export type AgingLines = {
	/** Whether the unit says when an item counts as blocked. Only the tab knows, so elsewhere the chart is not rated. */
	readonly hasBlockedConfig?: boolean;
};

export function useAgingChart(
	unit: ChartUnit,
	range: DayRange,
	{ hasBlockedConfig }: AgingLines = {},
): ChartView {
	const terms = useRagTerms();
	const { sleRiskValues, riskStatus, isRiskMissing } = useSleRiskOfItems(
		unit,
		range,
	);
	const inProgress = useMetricRead(itemsInProgressRead, unit, range);
	const cycleTimes = useMetricRead(cycleTimePercentilesRead(), unit, range);
	const ageInState = useMetricRead(ageInStateRead, unit, range);
	const ages = useMetricRead(workItemAgePercentilesRead, unit, range);
	const state = queriesStateOf(
		[
			inProgress.progress,
			cycleTimes.progress,
			ageInState.progress,
			ages.progress,
		],
		true,
	);
	const items = inProgress.answer ?? [];
	const perStatePercentileValues = ageInState.answer ?? [];
	const doingStates = [...(unit.doingStates ?? [])];
	// The items are a snapshot of the last day, so time in a state is measured up to that day too.
	const lastDay = dayOf(range.to);

	return {
		status: combineWidgetStatuses([state.status, riskStatus]),
		hasContentToDim: state.hasData,
		isIncomplete: isRiskMissing,
		body: state.hasData && (
			<WorkItemAgingChart
				inProgressItems={items}
				sleRiskValues={sleRiskValues}
				percentileValues={cycleTimes.answer ?? []}
				serviceLevelExpectation={unit.sle ?? null}
				sleRangeInDays={unit.sleRangeInDays}
				doingStates={doingStates}
				perStatePercentileValues={perStatePercentileValues}
				workItemAgePercentileValues={ages.answer ?? []}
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
						items.map((item) => ({
							workItemAge: item.workItemAge,
							isBlocked: item.isBlocked,
							isStale: item.isStale === true,
						})),
						terms,
					),
		viewData: {
			...inFlightItemsOf(unit, items, sleRiskValues, terms),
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
