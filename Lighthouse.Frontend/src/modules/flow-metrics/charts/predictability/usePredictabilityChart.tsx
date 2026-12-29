import { useState } from "react";
import { useChartChoice } from "../../../../components/Common/Charts/chartSettings";
import ThroughputChartFilterToggle from "../../../../components/Common/Charts/ThroughputChart/ThroughputChartFilterToggle";
import { useLicenseRestrictions } from "../../../../hooks/useLicenseRestrictions";
import { computePredictabilityScoreRag } from "../../../../pages/Common/MetricsView/ragRulesOverview";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import {
	filteredPredictabilityRead,
	predictabilityRead,
} from "../../reads/predictabilityRead";
import { useMetricRead } from "../../reads/useMetricRead";
import type { ChartUnit } from "../chartUnit";
import type { ChartView } from "../standAloneChart";
import { useForecastFilterStillThere } from "../useLostSource";
import PredictabilityBody from "./PredictabilityBody";

export const predictabilityChartReads = [predictabilityRead] as const;

export function usePredictabilityChart(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const [filtered, setFiltered] = useChartChoice("filtered", useState(false));
	const { licenseStatus } = useLicenseRestrictions();
	const terms = useRagTerms();
	const everything = useMetricRead(predictabilityRead, unit, range);
	const passingTheFilter = useMetricRead(
		filteredPredictabilityRead,
		unit,
		range,
		filtered,
	);

	const unfiltered = everything.answer;
	// Until the filtered answer for this range lands the chart keeps the score of everything.
	const shown =
		filtered && !passingTheFilter.progress.isPending
			? (passingTheFilter.answer ?? unfiltered)
			: unfiltered;

	const view: ChartView = {
		status: queriesStateOf(
			filtered
				? [everything.progress, passingTheFilter.progress]
				: [everything.progress],
			true,
		).status,
		hasContentToDim: unfiltered !== null,
		body: shown && (
			<PredictabilityBody
				data={shown}
				filterToggle={
					<ThroughputChartFilterToggle
						isPremium={licenseStatus?.canUsePremiumFeatures ?? false}
						hasFilter={unit.hasThroughputFilter}
						filtered={filtered}
						onChange={setFiltered}
					/>
				}
			/>
		),
		header: computePredictabilityScoreRag(
			unfiltered?.predictabilityScore ?? null,
			terms,
		),
	};
	return useForecastFilterStillThere(
		view,
		filtered && setFiltered === undefined,
		unit,
	);
}
