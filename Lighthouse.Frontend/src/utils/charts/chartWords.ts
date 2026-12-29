import { TERMINOLOGY_KEYS } from "../../models/TerminologyKeys";

/** The names of the charts that are named after the items of the unit's level and nothing else. */
export const itemChartWordsOf = (itemsWord: string) => ({
	throughput: `${itemsWord} Completed`,
	wipOverTime: `${itemsWord} In Progress Over Time`,
	arrivals: `${itemsWord} Started`,
});

/** What the age of all items together is called wherever a chart is about it. */
export const totalAgeTitleOf = (ageTerm: string): string => `Total ${ageTerm}`;

/** What the size of the items is called wherever a chart or a tile is about it. */
export const sizeTitleOf = (itemsTerm: string): string => `${itemsTerm} Size`;

type WordsOfTheReader = {
	readonly getTerm: (key: string) => string;
	/** What the level of the unit calls its items. */
	readonly itemsWord: string;
	/** What the size of those items is called. */
	readonly sizeTitle: string;
};

type ChartWords = {
	/** What the chart is picked by, and its title in a report. */
	readonly name: string;
	/** What the Metrics tab titles it, where that is not its name. */
	readonly heading?: string;
};

const processBehaviourOf = (measure: string): ChartWords => ({
	name: `${measure} Process Behaviour Chart`,
});

const largeChartWordsOf = ({
	getTerm,
	itemsWord,
	sizeTitle,
}: WordsOfTheReader) => {
	const items = itemChartWordsOf(itemsWord);
	const cycleTime = getTerm(TERMINOLOGY_KEYS.CYCLE_TIME);
	const totalAge = totalAgeTitleOf(getTerm(TERMINOLOGY_KEYS.WORK_ITEM_AGE));
	return {
		cycleScatter: { name: `${cycleTime} Scatterplot`, heading: cycleTime },
		aging: { name: `${getTerm(TERMINOLOGY_KEYS.WORK_ITEM)} Aging` },
		throughput: { name: items.throughput },
		wipOverTime: { name: items.wipOverTime },
		totalWorkItemAgeOverTime: { name: `${itemsWord} ${totalAge} Over Time` },
		arrivals: { name: items.arrivals },
		stacked: { name: "Simplified Cumulative Flow Diagram" },
		loadBalanceMatrix: { name: "Load Balance Matrix" },
		stateTimeCumulative: { name: "Cumulative Time per State" },
		blockedCountHistory: {
			name: `${getTerm(TERMINOLOGY_KEYS.BLOCKED)} Over Time`,
		},
		predictabilityScoreDetails: { name: "Predictability Score" },
		percentilesOverTime: { name: "Percentiles Over Time" },
		withinSleOverTime: {
			name: `Within ${getTerm(TERMINOLOGY_KEYS.SLE)} Over Time`,
		},
		pbcOverTime: { name: "PBC Over Time" },
		throughputPbc: processBehaviourOf(getTerm(TERMINOLOGY_KEYS.THROUGHPUT)),
		arrivalsPbc: processBehaviourOf("Arrivals"),
		wipPbc: processBehaviourOf(getTerm(TERMINOLOGY_KEYS.WORK_IN_PROGRESS)),
		totalWorkItemAgePbc: processBehaviourOf(totalAge),
		cycleTimePbc: processBehaviourOf(cycleTime),
		featureSizePbc: processBehaviourOf(sizeTitle),
		workDistribution: { name: "Work Distribution" },
		featureSize: { name: sizeTitle },
		estimationVsCycleTime: { name: `Estimation vs. ${cycleTime}` },
	};
};

export type LargeChart = keyof ReturnType<typeof largeChartWordsOf>;
/** The charts whose names say what the unit calls its items. */
export type ItemChart =
	keyof ReturnType<typeof itemChartWordsOf> | "totalWorkItemAgeOverTime";

/** What every large chart is called, in the words of the organisation. */
export const chartWordsOf: (
	words: WordsOfTheReader,
) => Readonly<Record<LargeChart, ChartWords>> = largeChartWordsOf;
