import PredictabilityScoreOverviewWidget from "../../../../pages/Common/MetricsView/PredictabilityScoreOverviewWidget";
import { computePredictabilityScoreRag } from "../../../../pages/Common/MetricsView/ragRulesOverview";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import { predictabilityComparisonRead } from "../../reads/predictabilityComparisonRead";
import { predictabilityRead } from "../../reads/predictabilityRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { answerBeside } from "../answerBeside";
import type { ChartUnit } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const predictabilityTileReads = [
	predictabilityRead,
	predictabilityComparisonRead,
] as const;

export function usePredictabilityTile(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const { answer, progress } = useMetricRead(predictabilityRead, unit, range);
	const comparison = useMetricRead(predictabilityComparisonRead, unit, range);
	const { status } = fetchKeyStateOf([progress], true);

	return {
		status,
		hasContentToDim: answer !== null,
		body: answer && (
			<PredictabilityScoreOverviewWidget score={answer.predictabilityScore} />
		),
		header: computePredictabilityScoreRag(
			answer?.predictabilityScore ?? null,
			terms,
		),
		trend: answerBeside(status, comparison) ?? undefined,
	};
}
