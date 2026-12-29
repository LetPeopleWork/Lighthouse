import { Typography } from "@mui/material";
import EstimationVsCycleTimeChart from "../../../../components/Common/Charts/EstimationVsCycleTimeChart";
import { computeEstimationVsCycleTimeRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import {
	type EstimateAgainstCycleTime,
	estimateAgainstCycleTimeRead,
} from "../../reads/estimationRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const estimationChartReads = [estimateAgainstCycleTimeRead] as const;

const keepsEstimates = (
	answer: EstimateAgainstCycleTime | null,
): answer is EstimateAgainstCycleTime =>
	answer !== null && answer.status !== "NotConfigured";

export function useEstimationChart(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const { answer, progress } = useMetricRead(
		estimateAgainstCycleTimeRead,
		unit,
		range,
	);
	const points = answer?.dataPoints ?? [];
	const itemsById = new Map(answer?.items.map((item) => [item.id, item]));

	return {
		status: queriesStateOf([progress], true).status,
		hasContentToDim: answer !== null,
		body:
			answer &&
			(keepsEstimates(answer) ? (
				<EstimationVsCycleTimeChart
					data={answer}
					workItemLookup={itemsById}
					ownerKind={ownerKindOf(unit)}
				/>
			) : (
				<Typography variant="body2" color="text.secondary">
					No estimates to show
				</Typography>
			)),
		isUntitled: points.length === 0,
		header: computeEstimationVsCycleTimeRag(
			answer?.status ?? "NotConfigured",
			points.map((point) => ({
				estimate: point.estimationNumericValue,
				cycleTime: point.cycleTime,
			})),
			terms,
		),
		viewData: {
			title: `${terms.workItems} with Estimates`,
			items: points
				.flatMap((point) => point.workItemIds.map((id) => itemsById.get(id)))
				.filter((item) => item !== undefined),
			context: "estimation",
			ownerKind: ownerKindOf(unit),
		},
	};
}

/**
 * Whether the Metrics tab gives the chart a frame at all. It does not before the unit is known to keep
 * estimates, because the frame could be taken away again, and it does to say that they could not be loaded.
 */
export function useIsEstimationChartPlaced(
	unit: ChartUnit,
	range: DayRange,
	isWanted: boolean,
): boolean {
	const { answer, progress } = useMetricRead(
		estimateAgainstCycleTimeRead,
		unit,
		range,
		isWanted,
	);
	return progress.isError || keepsEstimates(answer);
}
