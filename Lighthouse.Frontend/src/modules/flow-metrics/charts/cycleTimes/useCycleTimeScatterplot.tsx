import { useContext, useMemo } from "react";
import CycleTimeScatterPlotChart, {
	type CycleTimeScatterplotSettings,
	type NamedMeasure,
} from "../../../../components/Common/Charts/CycleTimeScatterPlotChart";
import type { IBlackoutPeriod } from "../../../../models/BlackoutPeriod";
import type { IPercentileValue } from "../../../../models/PercentileValue";
import { computeCycleTimeScatterplotRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import {
	combineWidgetStatuses,
	queriesStateOf,
} from "../../../../pages/Common/MetricsView/widgetStatus";
import { ApiServiceContext } from "../../../../services/Api/ApiServiceContext";
import type { IBlackoutPeriodService } from "../../../../services/Api/BlackoutPeriodService";
import { blackoutPeriodsRead } from "../../reads/blackoutPeriodsRead";
import { closedItemsRead } from "../../reads/closedItemsRead";
import { cycleTimeOutliersRead } from "../../reads/cycleTimeOutliersRead";
import { cycleTimePercentilesRead } from "../../reads/cycleTimePercentilesRead";
import { forgiven } from "../../reads/forgivenRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import { closedCycleTimesOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import { useChosenCycleTime } from "./useChosenCycleTime";

export const cycleTimeScatterplotReads = (
	blackoutPeriods: IBlackoutPeriodService,
) =>
	[
		closedItemsRead(),
		cycleTimePercentilesRead(),
		cycleTimeOutliersRead(),
		blackoutPeriodsRead(blackoutPeriods),
	] as const;

const NO_PERCENTILES: IPercentileValue[] = [];
const NO_BLACKOUTS: IBlackoutPeriod[] = [];

function useNamedMeasure(
	unit: ChartUnit,
	range: DayRange,
	definitionId: number | null,
): NamedMeasure | null {
	const { shown, status } = useChosenCycleTime(
		closedItemsRead,
		unit,
		range,
		definitionId,
	);
	// The dots do not wait for their lines, and stay without them when they cannot be loaded.
	const percentiles =
		useChosenCycleTime(cycleTimePercentilesRead, unit, range, definitionId)
			.current ?? NO_PERCENTILES;

	return useMemo(
		() =>
			definitionId === null
				? null
				: {
						answer: shown && {
							definitionId: shown.definitionId,
							items: shown.answer,
						},
						status,
						percentiles,
					},
		[definitionId, shown, status, percentiles],
	);
}

export function useCycleTimeScatterplot(
	unit: ChartUnit,
	range: DayRange,
	settings: CycleTimeScatterplotSettings,
): ChartView {
	const { definitionId } = settings;
	const { blackoutPeriodService } = useContext(ApiServiceContext);
	const terms = useRagTerms();
	const closed = useMetricRead(closedItemsRead(), unit, range);
	const percentiles = useMetricRead(cycleTimePercentilesRead(), unit, range);
	// Without the blackout periods the chart marks none, which is still worth showing.
	const blackouts = forgiven(
		useMetricRead(blackoutPeriodsRead(blackoutPeriodService), unit, range),
		NO_BLACKOUTS,
	);
	const outliers = useMetricRead(
		cycleTimeOutliersRead(definitionId),
		unit,
		range,
	);
	const named = useNamedMeasure(unit, range, definitionId);

	const outlierStatus = queriesStateOf([outliers.progress], true).status;
	const drawnFrom = queriesStateOf(
		[closed.progress, percentiles.progress, blackouts.progress],
		true,
	);

	return {
		status: combineWidgetStatuses([
			drawnFrom.status,
			outlierStatus,
			named?.status ?? "ready",
		]),
		hasContentToDim: drawnFrom.hasData,
		isIncomplete: blackouts.isMissing,
		body: closed.answer && percentiles.answer && blackouts.answer && (
			<CycleTimeScatterPlotChart
				{...settings}
				cycleTimeDataPoints={closed.answer}
				percentileValues={percentiles.answer}
				serviceLevelExpectation={unit.sle ?? null}
				blackoutPeriods={blackouts.answer}
				namedCycleTimeDefinitions={unit.cycleTimeDefinitions}
				named={named}
				ownerKind={ownerKindOf(unit)}
				// An item is never set apart by a limit that was drawn for another range.
				outliers={outlierStatus === "ready" ? outliers.answer : null}
				outliersPending={outlierStatus === "loading"}
			/>
		),
		header: computeCycleTimeScatterplotRag(
			unit.sle ?? null,
			(closed.answer ?? []).map(({ cycleTime }) => cycleTime),
			terms,
		),
		viewData: closedCycleTimesOf(unit, closed.answer, terms),
	};
}
