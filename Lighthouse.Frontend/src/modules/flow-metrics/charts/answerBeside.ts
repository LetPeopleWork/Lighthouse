import type { MetricsQuery } from "../../../hooks/useMetricsQuery";
import {
	fetchKeyStateOf,
	type WidgetStatus,
} from "../../../pages/Common/MetricsView/widgetStatus";

/**
 * What a tile shows beside the number it waits for. An older answer would look current there once the tile is no
 * longer dimmed, so then only the answer for the range on screen counts.
 */
export const answerBeside = <V>(
	statusOfTile: WidgetStatus,
	{ answer, progress }: MetricsQuery<V>,
): V | null =>
	statusOfTile === "ready" &&
	fetchKeyStateOf([progress], true).status !== "ready"
		? null
		: answer;
