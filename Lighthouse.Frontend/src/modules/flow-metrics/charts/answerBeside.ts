import type { MetricsQuery } from "../../../hooks/useMetricsQuery";
import {
	fetchKeyStateOf,
	type WidgetStatus,
} from "../../../pages/Common/MetricsView/widgetStatus";

/** The answer for the range on screen, never an older one that stands in while it is on its way. */
export const currentAnswerOf = <V>({
	answer,
	progress,
}: MetricsQuery<V>): V | null =>
	fetchKeyStateOf([progress], true).status === "ready" ? answer : null;

/**
 * What a tile shows beside the number it waits for. An older answer would look current there once the tile is no
 * longer dimmed, so then only the answer for the range on screen counts.
 */
export const answerBeside = <V>(
	statusOfTile: WidgetStatus,
	beside: MetricsQuery<V>,
): V | null =>
	statusOfTile === "ready" ? currentAnswerOf(beside) : beside.answer;
