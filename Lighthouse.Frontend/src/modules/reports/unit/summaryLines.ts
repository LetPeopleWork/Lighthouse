import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type {
	IReportWindow,
	IThenAndNow,
	ReportMetricKey,
	ReportMetricSide,
} from "../models/Report";
import {
	type ChangeKind,
	type ShownMetricLines,
	summariseChange,
} from "./panels/changeSummary";
import { inCatalogOrder, panelFor } from "./panels/reportPanelRegistry";
import { lineComparisonsOf } from "./panels/thenNowComparison";
import { windowDaysOf } from "./wizard/thenAndNow/thenAndNowDraft";

const CYCLE_TIME_PERCENTILES = ["p85", "p70", "p50"] as const;

const cycleTimeSampleSizeOf = (side: ReportMetricSide): number | null => {
	const values = CYCLE_TIME_PERCENTILES.map((key) => side[key]);
	const size = values
		.map((value) => value?.sampleSize)
		.find((sampleSize) => sampleSize !== null && sampleSize !== undefined);
	if (size !== undefined) return size;
	return values.some((value) => value?.absentReason === "no-finished-items")
		? 0
		: null;
};

/**
 * How many Work Items closed in the window. Throughput counts every one that finished, so a report that captured it
 * reads its total and agrees with the Throughput panel. An older report falls back to the Work Items behind its
 * Cycle Time percentiles, which leaves out any whose Cycle Time could not be measured.
 */
const closedCountOf = (
	throughputSide: ReportMetricSide | undefined,
	cycleTimeSide: ReportMetricSide | undefined,
): number | null => {
	const total = throughputSide?.total?.value;
	if (total !== null && total !== undefined) return total;
	return cycleTimeSide === undefined
		? null
		: cycleTimeSampleSizeOf(cycleTimeSide);
};

/** "38 Work Items closed" in the instance's words, or nothing for a side whose count was never captured. */
export const closedLineOf = (
	throughputSide: ReportMetricSide | undefined,
	cycleTimeSide: ReportMetricSide | undefined,
	getTerm: (key: string) => string,
): string | null => {
	const count = closedCountOf(throughputSide, cycleTimeSide);
	if (count === null) return null;
	const term = getTerm(
		count === 1 ? TERMINOLOGY_KEYS.WORK_ITEM : TERMINOLOGY_KEYS.WORK_ITEMS,
	);
	return `${count} ${term} closed`;
};

/** A window's first and last day and its length; the length alone where a day cannot be read. */
export const windowLineOf = (reportWindow: IReportWindow): string => {
	const length = `${reportWindow.lengthDays} ${reportWindow.lengthDays === 1 ? "day" : "days"}`;
	const days = windowDaysOf(reportWindow.start, reportWindow.end);
	return days === null ? length : `${days} · ${length}`;
};

const CHANGE_WORDS: Record<ChangeKind, string> = {
	improved: "Improved",
	worse: "Got worse",
	mixed: "Mixed",
	unchanged: "Unchanged",
};

/** Each shown metric that has a panel and was captured, its lines judged as its panel shows them. */
const shownMetricLinesOf = (
	thenAndNow: IThenAndNow,
	shownMetricKeys: readonly ReportMetricKey[],
): ShownMetricLines[] =>
	inCatalogOrder(shownMetricKeys).flatMap((key) => {
		const panel = panelFor(key);
		const metric = thenAndNow.metrics[key];
		if (panel === undefined || metric === null || metric === undefined)
			return [];
		return [{ key, lines: lineComparisonsOf(metric, panel) }];
	});

/** The shown metrics grouped by which way they moved, each group in words that name them as their panels are titled. */
export const changeGroupLinesOf = (
	thenAndNow: IThenAndNow,
	shownMetricKeys: readonly ReportMetricKey[],
	getTerm: (key: string) => string,
): readonly { readonly kind: ChangeKind; readonly text: string }[] =>
	summariseChange(shownMetricLinesOf(thenAndNow, shownMetricKeys)).map(
		({ kind, keys }) => {
			const names = keys.map((key) => panelFor(key)?.titleOf(getTerm) ?? key);
			return { kind, text: `${CHANGE_WORDS[kind]}: ${names.join(", ")}` };
		},
	);
