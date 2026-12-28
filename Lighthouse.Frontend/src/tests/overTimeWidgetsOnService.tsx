import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { useState } from "react";
import type { ChartUnit } from "../modules/flow-metrics/charts/chartUnit";
import { usePercentilesOverTimeWithSelection } from "../modules/flow-metrics/charts/overTime/usePercentilesOverTimeChart";
import { useProcessBehaviourOverTimeWithMetric } from "../modules/flow-metrics/charts/overTime/useProcessBehaviourOverTimeChart";
import { useWithinSleOverTimeWithHorizon } from "../modules/flow-metrics/charts/overTime/useWithinSleOverTimeChart";
import type { ChartView } from "../modules/flow-metrics/charts/standAloneChart";
import type { DayRange } from "../modules/flow-metrics/reads/metricRead";
import { useReportWidgetStatus } from "../pages/Common/MetricsView/widgetStatus";
import { formatLocalDate } from "../utils/date/localDate";
import { flowMetricsComeFrom } from "./flowMetricsFromService";

/**
 * The charts over time as the Metrics tab draws them, answered by a metrics service of the test's own. A test file
 * using one mocks `askGraphQl` with `flowMetricsFromService`.
 */
type Props = {
	readonly owner: {
		readonly ownerId: number;
		readonly ownerUpdatedAt: number;
	};
	readonly metricsService: unknown;
	readonly startDate: Date;
	readonly endDate: Date;
	readonly ownerType?: "team" | "portfolio";
};

function Chart({
	useChart,
	owner,
	startDate,
	endDate,
	ownerType = "team",
}: Props & {
	readonly useChart: (unit: ChartUnit, range: DayRange) => ChartView;
}) {
	const unit = {
		level: ownerType === "team" ? 1 : 3,
		number: owner.ownerId,
		updatedAt: owner.ownerUpdatedAt,
	} as ChartUnit;
	const { body, status, hasContentToDim } = useChart(unit, {
		from: formatLocalDate(startDate),
		to: formatLocalDate(endDate),
	});
	useReportWidgetStatus(status, hasContentToDim);
	return body;
}

const onService = (useChart: (unit: ChartUnit, range: DayRange) => ChartView) =>
	function OverTimeChartOnService(props: Props) {
		const [client] = useState(() => new QueryClient());
		flowMetricsComeFrom(props.metricsService);
		return (
			<QueryClientProvider client={client}>
				<Chart useChart={useChart} {...props} />
			</QueryClientProvider>
		);
	};

export const PercentilesOverTimeOnService = onService(
	usePercentilesOverTimeWithSelection,
);
export const PbcOverTimeOnService = onService(
	useProcessBehaviourOverTimeWithMetric,
);
export const WithinSleOverTimeOnService = onService(
	useWithinSleOverTimeWithHorizon,
);
