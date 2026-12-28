import { notifyManager } from "@tanstack/react-query";
import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { metricsOwnerKeyOf } from "../../../hooks/metricsOwnerKey";
import { metricsQueryOptions } from "../../../hooks/useMetricsQuery";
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
import type { DayRange, MetricRead, UnitAsked } from "./metricRead";
import { sleRiskRead } from "./sleRiskRead";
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

describe("when a read asks the server", () => {
	it("asks fresh, never retries and keeps no cache, as every metrics request does", () => {
		expect(metricsQueryOptions).toStrictEqual({
			staleTime: 0,
			gcTime: 0,
			retry: false,
			refetchOnWindowFocus: false,
			refetchOnReconnect: false,
		});
	});

	it("names a unit by its number and the moment of its last update, and nothing else", () => {
		const unit = { id: 7, lastUpdated: new Date(Date.UTC(2024, 2, 1, 8, 30)) };

		expect(
			metricsOwnerKeyOf({ ...unit, name: "Renamed" } as never),
		).toStrictEqual({
			ownerId: 7,
			ownerUpdatedAt: Date.UTC(2024, 2, 1, 8, 30),
		});
		expect(
			metricsOwnerKeyOf({ ...unit, lastUpdated: new Date(0) }).ownerUpdatedAt,
		).toBe(0);
	});

	it("asks for the SLE risk once whatever the range, and again only for an updated unit", async () => {
		const getSleRisk = vi.fn().mockResolvedValue([]);
		flowMetricsComeFrom({ getSleRisk });
		const { rerender } = renderHook(
			({ unit, range }: { unit: UnitAsked; range: DayRange }) =>
				useMetricRead(sleRiskRead, unit, range),
			{
				wrapper: surroundings(),
				initialProps: { unit: leafUnit, range: january },
			},
		);
		await actAndSettle(() => {});

		await actAndSettle(() => rerender({ unit: leafUnit, range: february }));
		await actAndSettle(() =>
			rerender({ unit: { ...leafUnit }, range: february }),
		);
		expect(getSleRisk).toHaveBeenCalledTimes(1);

		await actAndSettle(() =>
			rerender({ unit: { ...leafUnit, updatedAt: 2 }, range: february }),
		);
		expect(getSleRisk).toHaveBeenCalledTimes(2);
	});
});
