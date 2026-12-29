import { TERMINOLOGY_KEYS } from "../../models/TerminologyKeys";

/** The headings of the charts that are named after the items of the unit's level and nothing else. */
export const itemChartWordsOf = (itemsWord: string) => ({
	throughput: `${itemsWord} Completed`,
	wipOverTime: `${itemsWord} In Progress Over Time`,
	totalWorkItemAgeOverTime: `${itemsWord} Total Work Item Age Over Time`,
	arrivals: `${itemsWord} Started`,
});

type WordsOfTheReader = {
	readonly getTerm: (key: string) => string;
	/** What the level of the unit calls its items. */
	readonly itemsWord: string;
	/** What the size of those items is called. */
	readonly sizeTitle: string;
};

const processBehaviourOf = (measure: string) =>
	`${measure} Process Behaviour Chart`;

/** The heading of every large chart, in the words of the organisation. */
export const chartWordsOf = ({
	getTerm,
	itemsWord,
	sizeTitle,
}: WordsOfTheReader) => {
	const cycleTime = getTerm(TERMINOLOGY_KEYS.CYCLE_TIME);
	return {
		...itemChartWordsOf(itemsWord),
		cycleScatter: cycleTime,
		aging: `${getTerm(TERMINOLOGY_KEYS.WORK_ITEM)} Aging`,
		stacked: "Simplified Cumulative Flow Diagram",
		loadBalanceMatrix: "Load Balance Matrix",
		stateTimeCumulative: "Cumulative Time per State",
		blockedCountHistory: `${getTerm(TERMINOLOGY_KEYS.BLOCKED)} Over Time`,
		predictabilityScoreDetails: "Predictability Score",
		percentilesOverTime: "Percentiles Over Time",
		withinSleOverTime: `Within ${getTerm(TERMINOLOGY_KEYS.SLE)} Over Time`,
		pbcOverTime: "PBC Over Time",
		throughputPbc: processBehaviourOf(getTerm(TERMINOLOGY_KEYS.THROUGHPUT)),
		arrivalsPbc: processBehaviourOf("Arrivals"),
		wipPbc: processBehaviourOf(getTerm(TERMINOLOGY_KEYS.WORK_IN_PROGRESS)),
		totalWorkItemAgePbc: processBehaviourOf(
			`Total ${getTerm(TERMINOLOGY_KEYS.WORK_ITEM_AGE)}`,
		),
		cycleTimePbc: processBehaviourOf(cycleTime),
		featureSizePbc: processBehaviourOf(sizeTitle),
		workDistribution: "Work Distribution",
		featureSize: sizeTitle,
		estimationVsCycleTime: `Estimation vs. ${cycleTime}`,
	};
};

export type LargeChart = keyof ReturnType<typeof chartWordsOf>;
export type ItemChart = keyof ReturnType<typeof itemChartWordsOf>;
