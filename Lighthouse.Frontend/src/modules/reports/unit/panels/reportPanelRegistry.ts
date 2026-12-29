import type React from "react";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import type { ReportMetricKey } from "../../models/Report";
import type { IReportMetric } from "../../models/thenAndNowReport";
import ArrivalsPanel, {
	ARRIVALS_CHANGE_LINES,
	ARRIVALS_CHOICES,
} from "./ArrivalsPanel";
import CycleTimePanel, { PERCENTILES } from "./CycleTimePanel";
import { SPREAD_LINES } from "./DailySpreadPanel";
import ThroughputPanel, { CHANGE_LINES } from "./ThroughputPanel";
import type { ChangeLine, DirectionOfGood } from "./thenNowComparison";
import WipPanel from "./WipPanel";
import WorkItemAgePanel from "./WorkItemAgePanel";

/** A line a panel draws on both sides and judges in its change column. */
export interface ReportPanelLine extends ChangeLine {
	/** Leads the line on each side. */
	readonly icon?: React.ReactNode;
	/** Colours the value; without it the value reads in the text's own colour. */
	readonly colour?: string;
}

/** Everything a panel draws comes in through its props, so the same props always draw the same panel. */
export interface ReportPanelProps {
	title: string;
	metric: IReportMetric;
	/** The lines to draw, in their row order. */
	lines: readonly ReportPanelLine[];
	/** The keys of the panel's choices that the report shows. */
	chosen: readonly string[];
	workItem: string;
	workItems: string;
	directionOfGood: DirectionOfGood;
}

type TermOf = (key: string) => string;

export interface ReportPanelDefinition {
	component: React.FC<Readonly<ReportPanelProps>>;
	/** What the metric is called: the instance's word for it, or a fixed name where it has none. */
	nameOf: (getTerm: TermOf) => string;
	/** The panel's title, where it says more than the metric's name. */
	titleOf?: (getTerm: TermOf) => string;
	directionOfGood: DirectionOfGood;
	/** Every line the panel can draw a change mark on, in its row order. */
	changeLines: readonly ReportPanelLine[];
	/** What the creator of a report chooses among inside the panel. */
	choices: readonly Pick<ReportPanelLine, "key" | "label">[];
}

/** One entry per metric this version can show; a report from a later version may still name a key with none. */
export const reportPanelRegistry = {
	"cycle-time": {
		component: CycleTimePanel,
		nameOf: (getTerm) => getTerm(TERMINOLOGY_KEYS.CYCLE_TIME),
		directionOfGood: "lower",
		changeLines: PERCENTILES,
		choices: PERCENTILES,
	},
	throughput: {
		component: ThroughputPanel,
		nameOf: (getTerm) => getTerm(TERMINOLOGY_KEYS.THROUGHPUT),
		directionOfGood: "higher",
		changeLines: CHANGE_LINES,
		choices: CHANGE_LINES,
	},
	wip: {
		component: WipPanel,
		nameOf: (getTerm) => getTerm(TERMINOLOGY_KEYS.WIP),
		directionOfGood: "lower",
		changeLines: SPREAD_LINES,
		choices: SPREAD_LINES,
	},
	"work-item-age": {
		component: WorkItemAgePanel,
		nameOf: (getTerm) => getTerm(TERMINOLOGY_KEYS.WORK_ITEM_AGE),
		titleOf: (getTerm) => `Total ${getTerm(TERMINOLOGY_KEYS.WORK_ITEM_AGE)}`,
		directionOfGood: "lower",
		changeLines: SPREAD_LINES,
		choices: SPREAD_LINES,
	},
	arrivals: {
		component: ArrivalsPanel,
		nameOf: () => "Arrivals",
		directionOfGood: "lower",
		changeLines: ARRIVALS_CHANGE_LINES,
		choices: ARRIVALS_CHOICES,
	},
} satisfies Record<ReportMetricKey, ReportPanelDefinition>;

export const panelFor = (
	key: ReportMetricKey,
): ReportPanelDefinition | undefined =>
	(
		reportPanelRegistry as Partial<
			Record<ReportMetricKey, ReportPanelDefinition>
		>
	)[key];

/** What a metric is called; one from a later version goes by its key. */
export const metricNameOf = (key: ReportMetricKey, getTerm: TermOf): string =>
	panelFor(key)?.nameOf(getTerm) ?? key;

/** What a metric's panel is titled, which is also how the header names it. */
export const panelTitleOf = (key: ReportMetricKey, getTerm: TermOf): string =>
	panelFor(key)?.titleOf?.(getTerm) ?? metricNameOf(key, getTerm);

/** What a number of a metric is called on its own: its panel's label, led by a capital; nothing for one no panel draws. */
export const numberNameOf = (
	key: ReportMetricKey,
	number: string,
): string | undefined => {
	const label = panelFor(key)?.choices.find(
		(choice) => choice.key === number,
	)?.label;
	return label && `${label.charAt(0).toUpperCase()}${label.slice(1)}`;
};
