import { Typography } from "@mui/material";
import { useContext } from "react";
import { ChartSettingsContext } from "../../../../components/Common/Charts/chartSettings";
import FeatureSizeScatterPlotChart from "../../../../components/Common/Charts/FeatureSizeScatterPlotChart";
import type { IPercentileValue } from "../../../../models/PercentileValue";
import FeatureSizePercentilesWidget from "../../../../pages/Common/MetricsView/FeatureSizePercentilesWidget";
import { computeFeatureSizeRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import type { RagTerms } from "../../../../pages/Common/MetricsView/ragTypes";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { sizeAgainstEstimateRead } from "../../reads/estimationRead";
import { featureSizesRead } from "../../reads/featureSizesRead";
import type { FeatureRow } from "../../reads/flowItemFields";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { type ChartUnit, hasSizedItems, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const featureSizePercentilesTileReads = [featureSizesRead] as const;

/** A unit on the lowest level has no estimates to lay over its sizes, so it asks for none. */
export const featureSizeChartReads = (unit: Pick<ChartUnit, "level">) =>
	hasSizedItems(unit)
		? [featureSizesRead, sizeAgainstEstimateRead]
		: [featureSizesRead];

/** What stands in while no answer has come yet. */
const NO_SIZES: {
	readonly features: FeatureRow[];
	readonly percentiles: IPercentileValue[];
	readonly hiddenCount: number;
} = { features: [], percentiles: [], hiddenCount: 0 };

export type RangeOnItsWayOut = {
	/** Whether the reader has chosen a range that is not asked for yet, so the answer shown is of the one they leave. */
	readonly isCommitPending?: boolean;
};

/** Only the Features still to be finished are rated against the percentiles. */
const ratingOf = (
	features: readonly FeatureRow[],
	percentiles: IPercentileValue[],
	terms: RagTerms,
) =>
	computeFeatureSizeRag(
		percentiles,
		features
			.filter(
				({ size, stateCategory }) =>
					size !== undefined &&
					(stateCategory === "ToDo" || stateCategory === "Doing"),
			)
			.map(({ size }) => size),
		terms,
	);

export function useFeatureSizeChart(
	unit: ChartUnit,
	range: DayRange,
	{ isCommitPending = false }: RangeOnItsWayOut = {},
): ChartView {
	const terms = useRagTerms();
	const isEstimated = hasSizedItems(unit);
	const sizes = useMetricRead(featureSizesRead, unit, range);
	const estimates = useMetricRead(
		sizeAgainstEstimateRead,
		unit,
		range,
		isEstimated,
	);
	const { status, hasData } = queriesStateOf(
		isEstimated ? [sizes.progress, estimates.progress] : [sizes.progress],
		true,
	);
	const { features, percentiles, hiddenCount } = sizes.answer ?? NO_SIZES;
	// Until the dates on screen have answered, nobody knows how many Features are left out.
	const isHiddenCountUnknown =
		!isEstimated && (isCommitPending || status !== "ready");
	const isToldToUseEstimates =
		useContext(ChartSettingsContext)?.sizeAgainst === "estimation";
	const hasEstimates =
		isEstimated &&
		estimates.answer?.status === "Ready" &&
		!!estimates.answer.estimationUnit;
	const isWithoutItsEstimates =
		isToldToUseEstimates && status === "ready" && !hasEstimates;

	return {
		status,
		hasContentToDim: hasData,
		body: isWithoutItsEstimates ? (
			<Typography variant="body2" color="text.secondary">
				Estimates are no longer set up, so this chart cannot be drawn against
				them.
			</Typography>
		) : (
			hasData && (
				<FeatureSizeScatterPlotChart
					sizeDataPoints={features}
					hiddenCount={isHiddenCountUnknown ? null : hiddenCount}
					sizePercentileValues={percentiles}
					estimationData={(isEstimated ? estimates.answer : null) ?? undefined}
					ownerKind={ownerKindOf(unit)}
				/>
			)
		),
		header: ratingOf(features, percentiles, terms),
		viewData: {
			title: terms.features,
			items: features,
			hiddenCount: isHiddenCountUnknown ? 0 : hiddenCount,
			hiddenWord: "feature",
			context: "featureSize",
			ownerKind: ownerKindOf(unit),
		},
	};
}

export function useFeatureSizePercentilesTile(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const { answer, progress } = useMetricRead(featureSizesRead, unit, range);
	const { features, percentiles } = answer ?? NO_SIZES;

	return {
		status: queriesStateOf([progress], true).status,
		hasContentToDim: answer !== null,
		body: answer && (
			<FeatureSizePercentilesWidget
				data={{ ...answer.comparison, percentiles: answer.percentiles }}
			/>
		),
		header: ratingOf(features, percentiles, terms),
		trend: answer?.comparison.comparison,
		viewData: {
			title: `Closed ${terms.features}`,
			// A Feature sized by the default is left out of the percentiles, so the table leaves it out too.
			items: features.filter(
				({ stateCategory, size }) => stateCategory === "Done" && size > 0,
			),
			context: "featureSize",
			ownerKind: ownerKindOf(unit),
		},
	};
}
