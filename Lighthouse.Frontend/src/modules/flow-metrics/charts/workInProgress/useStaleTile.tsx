import { dayOf } from "../../../../hooks/useMetricsQuery";
import { computeStaleOverviewRag } from "../../../../pages/Common/MetricsView/ragRulesOverview";
import StaleOverviewWidget from "../../../../pages/Common/MetricsView/StaleOverviewWidget";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const staleTileReads = [itemsInProgressRead] as const;

export function useStaleTile(unit: ChartUnit, range: DayRange): ChartView {
	const terms = useRagTerms();
	const { answer, progress } = useMetricRead(itemsInProgressRead, unit, range);
	// The server judges staleness as of the range's end.
	const stale = (answer ?? []).filter((item) => item.isStale === true);

	return {
		status: fetchKeyStateOf([progress], true).status,
		hasContentToDim: answer !== null,
		body: answer && <StaleOverviewWidget staleCount={stale.length} />,
		header: computeStaleOverviewRag(
			stale.length,
			unit.hasStaleConfig ?? false,
			terms,
		),
		viewData: {
			title: `Stale ${terms.workItems}`,
			items: stale,
			context: "stale",
			ownerKind: ownerKindOf(unit),
			timeInStateColumn: { now: dayOf(range.to) },
		},
	};
}
