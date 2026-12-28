import { computeSleRiskRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import SleRiskWidget from "../../../../pages/Common/MetricsView/SleRiskWidget";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { sleRiskAtRiskSummary } from "../../../../utils/charts/sleRisk";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { sleRiskRead } from "../../reads/sleRiskRead";
import { useMetricRead, useQuestionOnScreen } from "../../reads/useMetricRead";
import type { ChartUnit } from "../chartUnit";
import { inFlightItemsOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";

export const sleRiskTileReads = [itemsInProgressRead, sleRiskRead] as const;

export function useSleRiskTile(unit: ChartUnit, range: DayRange): ChartView {
	const terms = useRagTerms();
	const items = useMetricRead(itemsInProgressRead, unit, range);
	// Never the answer of another unit: a count of items at risk would pass for this one's.
	const risk = useQuestionOnScreen(sleRiskRead, unit, range, true);
	const state = fetchKeyStateOf([items.progress, risk], true);
	const risks = risk.data ?? [];
	// No answer and a unit that published no target read the same, as they do in the list behind the tile.
	const atRisk = risks.length > 0 ? sleRiskAtRiskSummary(risks) : undefined;

	return {
		status: state.status,
		hasContentToDim: state.hasData,
		body: items.answer && <SleRiskWidget atRisk={atRisk} />,
		header: computeSleRiskRag(
			atRisk?.count ?? 0,
			items.answer?.length ?? 0,
			unit.sle ?? null,
			terms,
		),
		viewData: inFlightItemsOf(unit, items.answer, risks, terms),
	};
}
