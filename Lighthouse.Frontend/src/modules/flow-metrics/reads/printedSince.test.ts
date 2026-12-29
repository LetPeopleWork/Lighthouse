import {
	notifyManager,
	QueryClient,
	type UseQueryResult,
} from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { createElement, type ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../tests/actAndSettle";
import {
	january,
	leafUnit,
	surroundings,
} from "../../../tests/flowMetricsHarness";
import { readOf } from "./metricRead";
import { PrintedCharts } from "./PrintedCharts";
import { answeredSince } from "./printedSince";
import { useMetricRead } from "./useMetricRead";

const THE_PRINT_BEGAN = 1_000;

const answeredAt = (dataUpdatedAt: number) =>
	({
		status: "success",
		data: 7,
		dataUpdatedAt,
		isPending: false,
		isSuccess: true,
		isError: false,
		isFetching: true,
		isLoading: false,
	}) as UseQueryResult<number>;
const failedAt = (errorUpdatedAt: number) =>
	({
		status: "error",
		data: undefined,
		dataUpdatedAt: 0,
		errorUpdatedAt,
		isPending: false,
		isSuccess: false,
		isError: true,
		isFetching: true,
	}) as UseQueryResult<number>;

describe("What counts as answered for paper", () => {
	it.each([
		["an answer from the moment the print began", answeredAt(THE_PRINT_BEGAN)],
		["a failure from after it", failedAt(THE_PRINT_BEGAN + 1)],
	])("is %s", (_what, query) => {
		expect(answeredSince(query, THE_PRINT_BEGAN)).toBe(query);
	});

	it.each([
		["an answer", answeredAt(THE_PRINT_BEGAN - 1)],
		["a failure", failedAt(THE_PRINT_BEGAN - 1)],
	])("is not %s from before: it is still on its way", (_what, query) => {
		expect(answeredSince(query, THE_PRINT_BEGAN)).toMatchObject({
			data: undefined,
			isPending: true,
			isSuccess: false,
			isError: false,
			isLoading: true,
		});
	});

	it("is anything on screen", () => {
		const query = answeredAt(1);

		expect(answeredSince(query, null)).toBe(query);
	});
});

describe("A printed page whose question is never answered", () => {
	beforeEach(() => {
		notifyManager.setScheduler(queueMicrotask);
	});

	it("takes the question with it, so the next page asks again", async () => {
		const ask = vi
			.fn<() => Promise<number>>()
			.mockReturnValueOnce(new Promise(() => {}))
			.mockResolvedValueOnce(7);
		const read = readOf({
			name: "aNumber",
			askedOf: () => ({}),
			answer: ask,
			failureMessage: "",
		});
		const Around = surroundings(new QueryClient());
		const print = () =>
			renderHook(() => useMetricRead(read, leafUnit, january), {
				wrapper: ({ children }: { readonly children: ReactNode }) =>
					createElement(
						Around,
						null,
						createElement(PrintedCharts, null, children),
					),
			});
		const first = print();
		await actAndSettle(() => {});
		expect(first.result.current.progress.isPending).toBe(true);
		first.unmount();

		const second = print();
		await actAndSettle(() => {});

		expect(second.result.current.answer).toBe(7);
	});
});
