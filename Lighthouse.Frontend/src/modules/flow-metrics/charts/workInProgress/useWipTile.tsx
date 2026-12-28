import { dayOf } from "../../../../hooks/useMetricsQuery";
import { computeWipOverviewRag } from "../../../../pages/Common/MetricsView/ragRulesOverview";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import WipOverviewWidget from "../../../../pages/Common/MetricsView/WipOverviewWidget";
import {
	combineWidgetStatuses,
	fetchKeyStateOf,
} from "../../../../pages/Common/MetricsView/widgetStatus";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { wipComparisonRead } from "../../reads/snapshotComparisonRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { answerBeside } from "../answerBeside";
import type { ChartUnit } from "../chartUnit";
import { inFlightItemsOf } from "../itemLists";
import { useSleRiskOfItems, withSleRiskOf } from "../sleRisk/sleRiskOfUnit";
import type { ChartView } from "../standAloneChart";

export const wipTileReads = (unit: ChartUnit) =>
	withSleRiskOf(unit, [itemsInProgressRead, wipComparisonRead]);

export function useWipTile(unit: ChartUnit, range: DayRange): ChartView {
	const { sleRiskValues, riskStatus } = useSleRiskOfItems(unit, range);
	const terms = useRagTerms();
	const { answer, progress } = useMetricRead(itemsInProgressRead, unit, range);
	const comparison = useMetricRead(wipComparisonRead, unit, range);
	const status = combineWidgetStatuses([
		fetchKeyStateOf([progress], true).status,
		riskStatus,
	]);

	return {
		status,
		hasContentToDim: answer !== null,
		body: answer && (
			<WipOverviewWidget
				wipCount={answer.length}
				systemWipLimit={unit.wipLimit}
				title={`${unit.itemsWord} in Progress`}
			/>
		),
		header: computeWipOverviewRag(answer?.length ?? 0, unit.wipLimit, terms),
		trend: answerBeside(status, comparison) ?? undefined,
		viewData: {
			...inFlightItemsOf(unit, answer, sleRiskValues, terms),
			timeInStateColumn: { now: dayOf(range.to) },
		},
	};
}
