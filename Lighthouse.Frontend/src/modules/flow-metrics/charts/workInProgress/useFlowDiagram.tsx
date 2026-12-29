import StackedAreaChart from "../../../../components/Common/Charts/StackedAreaChart";
import { dayOf } from "../../../../hooks/metricsQuery";
import { useChartHeading } from "../../../../hooks/useChartHeading";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { computeSimplifiedCfdRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { extractWorkItems } from "../../../../pages/Common/MetricsView/workItemLookup";
import { useTerminology } from "../../../../services/TerminologyContext";
import { appColors } from "../../../../utils/theme/colors";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { workInProgressRead } from "../../reads/workInProgressRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";
import {
	startedAndClosedReads,
	useStartedAndClosed,
} from "../useStartedAndClosed";

export const flowDiagramReads = [
	...startedAndClosedReads,
	workInProgressRead,
] as const;

export function useFlowDiagram(unit: ChartUnit, range: DayRange): ChartView {
	const { getTerm } = useTerminology();
	const heading = useChartHeading("stacked");
	const { terms, started, closed, totals, progress } = useStartedAndClosed(
		unit,
		range,
	);
	const inProgress = useMetricRead(workInProgressRead, unit, range);
	const stillOpen = extractWorkItems(started?.workItemsPerUnitOfTime).filter(
		(item) => item.closedDate === null,
	);

	const { status, hasData } = queriesStateOf(
		[...progress, inProgress.progress],
		true,
	);

	return {
		status,
		// Nothing is drawn under the spinner until all three answers have been there once.
		hasContentToDim: hasData,
		body: hasData && started && closed && (
			<StackedAreaChart
				title={heading}
				startDate={dayOf(range.from)}
				areas={[
					{
						index: 1,
						title: "Doing",
						area: started,
						color: appColors.primary.light,
						startOffset: inProgress.answer?.getValueOnDay(0) ?? 0,
					},
					{
						index: 2,
						title: "Done",
						area: closed,
						color: appColors.secondary.light,
					},
				]}
			/>
		),
		header: computeSimplifiedCfdRag(
			totals.started,
			totals.closed,
			unit.wipLimit,
			terms,
		),
		viewData: {
			title: `Started and Closed ${getTerm(TERMINOLOGY_KEYS.WORK_ITEMS)}`,
			items: [
				...stillOpen,
				...extractWorkItems(closed?.workItemsPerUnitOfTime),
			],
			context: "startedAndClosed",
			ownerKind: ownerKindOf(unit),
		},
	};
}
