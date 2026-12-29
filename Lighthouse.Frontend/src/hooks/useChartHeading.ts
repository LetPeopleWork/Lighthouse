import { useContext } from "react";
import { ChartNaming } from "../context/ChartNaming";
import { useTerminology } from "../services/TerminologyContext";
import {
	chartWordsOf,
	type ItemChart,
	type LargeChart,
} from "../utils/charts/chartWords";
import { useSizeWords } from "./ItemSizeWord";

const useWordsOf = (chart: LargeChart, itemsWord: string) => {
	const { getTerm } = useTerminology();
	const { title: sizeTitle } = useSizeWords();
	return chartWordsOf({ getTerm, itemsWord, sizeTitle })[chart];
};

/** What a large chart is called wherever it is picked, and by the frame that has no chart to draw yet. */
export const useChartName = (chart: LargeChart, itemsWord: string): string =>
	useWordsOf(chart, itemsWord).name;

/** The title a large chart draws. A chart named after the unit's items has to say what they are called. */
export function useChartHeading(chart: ItemChart, itemsWord: string): string;
export function useChartHeading(chart: Exclude<LargeChart, ItemChart>): string;
export function useChartHeading(chart: LargeChart, itemsWord = ""): string {
	const naming = useContext(ChartNaming);
	const { name, heading = name } = useWordsOf(chart, itemsWord);
	return naming === "name" ? name : heading;
}
