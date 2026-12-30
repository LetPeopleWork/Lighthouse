import ThroughputChartFilterToggle from "../../../../components/Common/Charts/ThroughputChart/ThroughputChartFilterToggle";
import { dayOf } from "../../../../hooks/metricsQuery";
import { useChartHeading } from "../../../../hooks/useChartHeading";
import { useLicenseRestrictions } from "../../../../hooks/useLicenseRestrictions";
import { computeThroughputRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import {
	filteredThroughputRead,
	throughputRead,
} from "../../reads/throughputRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import { closedItemsOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import ThroughputBody from "./ThroughputBody";

export const throughputChartReads = [throughputRead] as const;

export type ThroughputSettings = {
	/** Whether the chart shows only what the forecast filter of the unit lets through. */
	readonly filtered: boolean;
	readonly onFilteredChange?: (filtered: boolean) => void;
};

export function useThroughputChart(
	unit: ChartUnit,
	range: DayRange,
	{ filtered, onFilteredChange }: ThroughputSettings,
): ChartView {
	const { licenseStatus } = useLicenseRestrictions();
	const terms = useRagTerms();
	const heading = useChartHeading("throughput", unit.itemsWord);
	const everything = useMetricRead(throughputRead, unit, range);
	const passingTheFilter = useMetricRead(
		filteredThroughputRead,
		unit,
		range,
		filtered,
	);

	const closed = everything.answer;
	// Until the filtered answer for this range lands the chart keeps the unfiltered one, so there is always
	// something to dim, and never a filtered picture of another range.
	const shown =
		filtered && !passingTheFilter.progress.isPending
			? (passingTheFilter.answer ?? closed)
			: closed;

	return {
		status: queriesStateOf(
			filtered
				? [everything.progress, passingTheFilter.progress]
				: [everything.progress],
			true,
		).status,
		hasContentToDim: closed !== null,
		body: shown && (
			<ThroughputBody
				title={heading}
				itemsWord={unit.itemsWord}
				startDate={dayOf(range.from)}
				data={shown}
				ownerKind={ownerKindOf(unit)}
				filterToggle={
					<ThroughputChartFilterToggle
						isPremium={licenseStatus?.canUsePremiumFeatures ?? false}
						hasFilter={unit.hasThroughputFilter}
						filtered={filtered}
						onChange={onFilteredChange}
					/>
				}
			/>
		),
		header: computeThroughputRag(
			closed?.valuesPerDay() ?? [],
			closed?.blackoutDayIndices ?? [],
			terms,
		),
		viewData: closedItemsOf(unit, closed),
	};
}
