import { computeWithinSleRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { UsageDataEventName } from "../../../../services/Api/UsageDataEventName";
import { useUsageDataReporter } from "../../../../services/UsageData/usageDataReporter";
import { closedItemsRead } from "../../reads/closedItemsRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { withinSleRead } from "../../reads/withinSleRead";
import { answerBeside } from "../answerBeside";
import type { ChartUnit } from "../chartUnit";
import { closedCycleTimesOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import WithinSleBody from "./WithinSleBody";

export const withinSleTileReads = [withinSleRead, closedItemsRead()] as const;

export function useWithinSleTile(unit: ChartUnit, range: DayRange): ChartView {
	const terms = useRagTerms();
	const reportUsage = useUsageDataReporter();
	const { answer, progress } = useMetricRead(withinSleRead, unit, range);
	const closed = useMetricRead(closedItemsRead(), unit, range);
	// The closed items only fill the list behind the tile, so the share does not wait for them.
	const { status } = fetchKeyStateOf([progress], true);

	return {
		status,
		hasContentToDim: answer !== null,
		body: answer && <WithinSleBody info={answer} />,
		// Until the share arrives the tile still needs its header, so the rating stays neutral.
		header: answer
			? computeWithinSleRag(answer, terms)
			: {
					ragStatus: "none",
					tipText: `The share of closed ${terms.workItems} that finished within the ${terms.sle}, next to the target.`,
				},
		trend: answer?.comparison,
		viewData: {
			...closedCycleTimesOf(unit, answerBeside(status, closed), terms),
			onOpened: () =>
				reportUsage({ name: UsageDataEventName.WithinSleListOpened }),
		},
	};
}
