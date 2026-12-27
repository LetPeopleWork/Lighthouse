import { notifyManager } from "@tanstack/react-query";
import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { RunChartData } from "../../../models/Metrics/RunChartData";
import { actAndSettle } from "../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../tests/flowMetricsFromService";
import {
	february,
	january,
	leafUnit,
	surroundings,
} from "../../../tests/flowMetricsHarness";
import { itemsInProgressRead } from "./itemsInProgressRead";
import type { DayRange, MetricRead } from "./metricRead";
import { useMetricRead } from "./useMetricRead";
import { workInProgressRead } from "./workInProgressRead";

vi.mock(
	"../../../services/Api/askGraphQl",
	() => import("../../../tests/flowMetricsFromService"),
);

/** An answer for each range end, given only when the test says so. */
const heldAnswers = <V>() => {
	const held = new Map<number, (answer: V) => void>();
	return {
		ask: (day: Date) =>
			new Promise<V>((resolve) => held.set(day.getMonth(), resolve)),
		give: (month: number, answer: V) =>
			actAndSettle(() => held.get(month)?.(answer)),
	};
};

async function readAcrossAChangeOfRange<V>(
	read: MetricRead<V>,
	answers: ReturnType<typeof heldAnswers<V>>,
	older: V,
) {
	const { result, rerender } = renderHook(
		(range: DayRange) => useMetricRead(read, leafUnit, range),
		{ wrapper: surroundings(), initialProps: january },
	);
	await answers.give(0, older);
	act(() => rerender(february));
	return result;
}

const expectOlderShownAsOlder = <V>(result: {
	current: ReturnType<typeof useMetricRead<V>>;
}) => {
	expect(result.current.progress).toMatchObject({
		isPending: true,
		isPlaceholderData: true,
	});
};

describe("an answer of an earlier range while the next one is on its way", () => {
	it.each([
		[
			"a read over a range",
			workInProgressRead,
			"getWorkInProgressOverTime",
			new RunChartData({ 0: [] }, 1, 0),
		],
		["a read of the last day", itemsInProgressRead, "getInProgressItems", []],
	] as const)(
		"%s hands it on as older, never as the current answer",
		async (_name, read, method, older) => {
			notifyManager.setScheduler(queueMicrotask);
			const answers = heldAnswers<unknown>();
			flowMetricsComeFrom({
				[method]: (_unit: number, first: Date, last?: Date) =>
					answers.ask(last ?? first),
			});

			const result = await readAcrossAChangeOfRange(
				read as MetricRead<unknown>,
				answers,
				older,
			);

			expectOlderShownAsOlder(result);
			expect(result.current.answer).toEqual(older);
		},
	);
});
