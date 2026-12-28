import { dayOf } from "../../../../hooks/useMetricsQuery";
import type { ISleRisk } from "../../../../models/Metrics/SleRisk";
import { computeWipOverviewRag } from "../../../../pages/Common/MetricsView/ragRulesOverview";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import WipOverviewWidget from "../../../../pages/Common/MetricsView/WipOverviewWidget";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { wipComparisonRead } from "../../reads/snapshotComparisonRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { answerBeside } from "../answerBeside";
import type { ChartUnit } from "../chartUnit";
import { inFlightItemsOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";

export const wipTileReads = [itemsInProgressRead, wipComparisonRead] as const;

export function useWipTile(
	unit: ChartUnit,
	range: DayRange,
	{ sleRiskValues = [] }: { readonly sleRiskValues?: ISleRisk[] } = {},
): ChartView {
	const terms = useRagTerms();
	const { answer, progress } = useMetricRead(itemsInProgressRead, unit, range);
	const comparison = useMetricRead(wipComparisonRead, unit, range);
	const { status } = fetchKeyStateOf([progress], true);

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
