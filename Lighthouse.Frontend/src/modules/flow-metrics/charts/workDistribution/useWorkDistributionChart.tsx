import { useContext, useRef } from "react";
import WorkDistributionChart from "../../../../components/Common/Charts/WorkDistributionChart";
import { useChartHeading } from "../../../../hooks/useChartHeading";
import { computeWorkDistributionRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import {
	combineWidgetStatuses,
	queriesStateOf,
} from "../../../../pages/Common/MetricsView/widgetStatus";
import { ApiServiceContext } from "../../../../services/Api/ApiServiceContext";
import { closedItemsRead } from "../../reads/closedItemsRead";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { type ParentNames, parentNamesRead } from "../../reads/parentNamesRead";
import { useMetricRead, useQuestionOnScreen } from "../../reads/useMetricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const workDistributionChartReads = () =>
	[closedItemsRead(), itemsInProgressRead] as const;

const NO_NAMES: ParentNames = new Map();

/** The names of the parents of the items; without them the chart shows the references instead. */
function useParentNames(
	unit: ChartUnit,
	range: DayRange,
	parents: readonly string[],
) {
	const { featureService } = useContext(ApiServiceContext);
	const references = [...new Set(parents.filter((parent) => parent?.trim()))];
	const isWanted = references.length > 0;
	const { data, isPending, isError } = useQuestionOnScreen(
		parentNamesRead(featureService, references),
		unit,
		range,
		isWanted,
	);
	return {
		names: data ?? NO_NAMES,
		areOnTheirWay: isWanted && isPending,
		areMissing: isWanted && isError,
	};
}

export function useWorkDistributionChart(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const heading = useChartHeading("workDistribution");
	const closed = useMetricRead(closedItemsRead(), unit, range);
	const inProgress = useMetricRead(itemsInProgressRead, unit, range);
	const { status, hasData: hasItems } = queriesStateOf(
		[closed.progress, inProgress.progress],
		true,
	);
	const items = [...(closed.answer ?? []), ...(inProgress.answer ?? [])];
	const parents = items.map((item) => item.parentWorkItemReference);
	// Not before both answers are in, or the names would be asked for twice.
	const parentNames = useParentNames(unit, range, hasItems ? parents : []);

	// The references are never shown first: until the names are there, what was drawn before them stays.
	const drawn = useRef<{ items: typeof items; names: ParentNames } | null>(
		null,
	);
	if (hasItems && !parentNames.areOnTheirWay) {
		drawn.current = { items, names: parentNames.names };
	}
	const picture = hasItems ? drawn.current : null;

	return {
		status: combineWidgetStatuses([
			status,
			parentNames.areOnTheirWay ? "loading" : "ready",
		]),
		hasContentToDim: picture !== null,
		isIncomplete: parentNames.areMissing,
		body: picture && (
			<WorkDistributionChart
				workItems={picture.items}
				parentNames={picture.names}
				title={heading}
				ownerKind={ownerKindOf(unit)}
			/>
		),
		header: computeWorkDistributionRag(
			parents.filter((parent) => !parent).length,
			items.length,
			unit.featureWip,
			new Set(parents.filter(Boolean)).size,
			terms,
		),
		viewData: {
			title: `${terms.workItems} Distribution`,
			items,
			context: "workDistribution",
			ownerKind: ownerKindOf(unit),
		},
	};
}
