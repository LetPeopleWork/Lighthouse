import FeaturesWorkedOnWidget from "../../../../pages/Common/MetricsView/FeaturesWorkedOnWidget";
import { computeFeaturesWorkedOnRag } from "../../../../pages/Common/MetricsView/ragRulesOverview";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import {
	featuresInProgressRead,
	featuresWorkedOnComparisonRead,
} from "../../reads/featuresWorkedOnRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead, useQuestionOnScreen } from "../../reads/useMetricRead";
import { currentAnswerOf } from "../answerBeside";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const featuresWorkedOnTileReads = [
	featuresInProgressRead,
	featuresWorkedOnComparisonRead,
] as const;

export function useFeaturesWorkedOnTile(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const inProgress = useQuestionOnScreen(
		featuresInProgressRead,
		unit,
		range,
		true,
	);
	const comparison = useMetricRead(featuresWorkedOnComparisonRead, unit, range);
	const state = fetchKeyStateOf([inProgress, comparison.progress], true);
	const features = inProgress.data ?? null;
	// The unit's own number, the same for every reader: those they may not open are counted too.
	const total = features && features.items.length + features.hiddenCount;
	const title = `${terms.features} being Worked On`;

	return {
		status: state.status,
		hasContentToDim: features !== null,
		body: total !== null && (
			<FeaturesWorkedOnWidget
				featureCount={total}
				featureWip={unit.featureWip}
				title={title}
			/>
		),
		header:
			total === null
				? undefined
				: computeFeaturesWorkedOnRag(total, unit.featureWip, terms),
		trend: currentAnswerOf(comparison) ?? undefined,
		viewData: features
			? {
					title,
					items: features.items,
					hiddenCount: features.hiddenCount,
					hiddenWord: "feature",
					context: "inProgress",
					ownerKind: ownerKindOf(unit),
				}
			: undefined,
	};
}
