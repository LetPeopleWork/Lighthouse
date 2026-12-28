import TotalWorkItemAgeWidget from "../../../../components/Common/Charts/TotalWorkItemAgeWidget";
import { computeTotalWorkItemAgeRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { totalWorkItemAgeComparisonRead } from "../../reads/snapshotComparisonRead";
import { totalWorkItemAgeRead } from "../../reads/totalWorkItemAgeRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { answerBeside } from "../answerBeside";
import type { ChartUnit } from "../chartUnit";
import { inFlightItemsOf } from "../itemLists";
import { useSleRiskOfItems, withSleRiskOf } from "../sleRisk/sleRiskOfUnit";
import type { ChartView } from "../standAloneChart";

export const totalAgeTileReads = (unit: ChartUnit) =>
	withSleRiskOf(unit, [
		totalWorkItemAgeRead,
		itemsInProgressRead,
		totalWorkItemAgeComparisonRead,
	]);

export function useTotalAgeTile(unit: ChartUnit, range: DayRange): ChartView {
	const { sleRiskValues } = useSleRiskOfItems(unit, range);
	const terms = useRagTerms();
	const total = useMetricRead(totalWorkItemAgeRead, unit, range);
	const items = useMetricRead(itemsInProgressRead, unit, range);
	const comparison = useMetricRead(totalWorkItemAgeComparisonRead, unit, range);
	const { status, hasData } = fetchKeyStateOf(
		[total.progress, items.progress],
		true,
	);

	return {
		status,
		hasContentToDim: hasData,
		body: hasData && total.answer !== null && (
			<TotalWorkItemAgeWidget totalAge={total.answer} />
		),
		header:
			total.answer === null
				? undefined
				: computeTotalWorkItemAgeRag(
						total.answer,
						items.answer?.length ?? 0,
						unit.wipLimit,
						unit.sleRangeInDays,
						terms,
					),
		trend: answerBeside(status, comparison) ?? undefined,
		viewData: inFlightItemsOf(unit, items.answer, sleRiskValues, terms),
	};
}
