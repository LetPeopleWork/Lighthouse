import FlowEfficiencyOverviewWidget from "../../../../pages/Common/MetricsView/FlowEfficiencyOverviewWidget";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { computeFlowEfficiencyFooter } from "../../../../pages/Common/MetricsView/widgetFooters";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { flowEfficiencyRead } from "../../reads/flowEfficiencyRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import type { ChartUnit } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const flowEfficiencyTileReads = [flowEfficiencyRead] as const;

export function useFlowEfficiencyTile(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const { answer, progress } = useMetricRead(flowEfficiencyRead, unit, range);

	return {
		status: fetchKeyStateOf([progress], true).status,
		hasContentToDim: answer !== null,
		body: answer && <FlowEfficiencyOverviewWidget info={answer} />,
		header: computeFlowEfficiencyFooter(answer, terms),
	};
}
