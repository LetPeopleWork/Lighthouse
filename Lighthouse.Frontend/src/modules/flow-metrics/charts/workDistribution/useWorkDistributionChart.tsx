import WorkDistributionChart from "../../../../components/Common/Charts/WorkDistributionChart";
import { useChartHeading } from "../../../../hooks/useChartHeading";
import { computeWorkDistributionRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { closedItemsRead } from "../../reads/closedItemsRead";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const workDistributionChartReads = () =>
	[closedItemsRead(), itemsInProgressRead] as const;

export function useWorkDistributionChart(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const heading = useChartHeading("workDistribution");
	const closed = useMetricRead(closedItemsRead(), unit, range);
	const inProgress = useMetricRead(itemsInProgressRead, unit, range);
	const { status, hasData } = queriesStateOf(
		[closed.progress, inProgress.progress],
		true,
	);
	const items = [...(closed.answer ?? []), ...(inProgress.answer ?? [])];
	const parents = items.map((item) => item.parentWorkItemReference);

	return {
		status,
		hasContentToDim: hasData,
		body: hasData && (
			<WorkDistributionChart
				workItems={items}
				title={heading}
				ownerKind={ownerKindOf(unit)}
			/>
		),
		header: computeWorkDistributionRag(
			parents.filter((parent) => !parent).length,
			items.length,
			unit.featureWip,
			new Set(parents.filter(Boolean)).size,
			terms,
		),
		viewData: {
			title: `${terms.workItems} Distribution`,
			items,
			context: "workDistribution",
			ownerKind: ownerKindOf(unit),
		},
	};
}
