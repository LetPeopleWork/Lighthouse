import { useQueryClient } from "@tanstack/react-query";
import BlockedItemsOverTimeChart from "../../../../components/Common/Charts/BlockedItemsOverTimeChart";
import type { MetricsQuery } from "../../../../hooks/useMetricsQuery";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import BlockedOverviewWidget from "../../../../pages/Common/MetricsView/BlockedOverviewWidget";
import { computeBlockedMaxAgeRag } from "../../../../pages/Common/MetricsView/blockedMaxAgeRag";
import { computeBlockedTrend } from "../../../../pages/Common/MetricsView/blockedTrend";
import { computeBlockedOverviewRag } from "../../../../pages/Common/MetricsView/ragRulesOverview";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { computeMaxBlockedAgeDays } from "../../../../pages/Common/MetricsView/widgetFooters";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { useTerminology } from "../../../../services/TerminologyContext";
import { parseLocalDate } from "../../../../utils/date/localDate";
import { blockedCountsRead, blockedItemsRead } from "../../reads/blockedRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

/** A value beside a number only counts when it belongs to the range on screen. */
const currentOf = <V,>({ answer, progress }: MetricsQuery<V>): V | null =>
	fetchKeyStateOf([progress], true).status === "ready" ? answer : null;

export const blockedTileReads = [blockedItemsRead, blockedCountsRead] as const;
export const blockedOverTimeChartReads = [
	blockedCountsRead,
	blockedItemsRead,
] as const;

export function useBlockedTile(unit: ChartUnit, range: DayRange): ChartView {
	const terms = useRagTerms();
	const blockedTerm = useTerminology().getTerm(TERMINOLOGY_KEYS.BLOCKED);
	const items = useMetricRead(blockedItemsRead, unit, range);
	const counts = useMetricRead(blockedCountsRead, unit, range);
	const { status } = fetchKeyStateOf([items.progress, counts.progress], true);
	const blocked = items.answer;
	const countsOfRange = currentOf(counts);

	return {
		status,
		hasContentToDim: blocked !== null,
		body: blocked && (
			<BlockedOverviewWidget
				blockedCount={blocked.length}
				title={blockedTerm}
			/>
		),
		header: computeBlockedOverviewRag(
			blocked?.length ?? 0,
			unit.hasBlockedConfig ?? false,
			terms,
		),
		trend: countsOfRange
			? computeBlockedTrend(
					countsOfRange,
					parseLocalDate(range.from) as Date,
					parseLocalDate(range.to) as Date,
				)
			: undefined,
		viewData: {
			title: `${terms.blocked} ${terms.workItems}`,
			items: currentOf(items) ?? [],
			context: "blocked",
			ownerKind: ownerKindOf(unit),
		},
	};
}

export function useBlockedOverTimeChart(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const blockedTerm = useTerminology().getTerm(TERMINOLOGY_KEYS.BLOCKED);
	const queryClient = useQueryClient();
	const counts = useMetricRead(blockedCountsRead, unit, range);
	// The age in the footer comes from the items, so the chart is complete only with both.
	const items = useMetricRead(blockedItemsRead, unit, range);
	const { status } = fetchKeyStateOf([counts.progress, items.progress], true);
	const loadBlockedItems = (day: string) => {
		const { queryKey, queryFn, staleTime } = blockedItemsRead.live(unit, {
			from: day,
			to: day,
		});
		return queryClient.query({ queryKey, queryFn, staleTime });
	};

	return {
		status,
		hasContentToDim: counts.answer !== null && items.answer !== null,
		body: counts.answer && items.answer && (
			<BlockedItemsOverTimeChart
				// A list opened for one unit and range does not survive the next.
				key={`${unit.level}:${unit.number}:${range.from}:${range.to}`}
				snapshots={counts.answer}
				loadBlockedItems={loadBlockedItems}
				title={`${blockedTerm} Over Time`}
				ownerKind={ownerKindOf(unit)}
			/>
		),
		header: computeBlockedMaxAgeRag(
			computeMaxBlockedAgeDays(currentOf(items) ?? [], Date.now()),
			unit.blockedStalenessThresholdDays ?? 0,
			terms,
		),
	};
}
