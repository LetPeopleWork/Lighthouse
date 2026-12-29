import { useSizeWords } from "../pages/Common/MetricsView/ItemSizeWord";
import { useTerminology } from "../services/TerminologyContext";
import {
	chartWordsOf,
	type ItemChart,
	type LargeChart,
} from "../utils/charts/chartWords";

/** The heading a large chart draws. A chart named after the unit's items has to say what they are called. */
export function useChartHeading(chart: ItemChart, itemsWord: string): string;
export function useChartHeading(chart: Exclude<LargeChart, ItemChart>): string;
export function useChartHeading(chart: LargeChart, itemsWord = ""): string {
	const { getTerm } = useTerminology();
	const { title: sizeTitle } = useSizeWords();
	return chartWordsOf({ getTerm, itemsWord, sizeTitle })[chart];
}
