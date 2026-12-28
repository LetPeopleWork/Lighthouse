import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { createElement, type ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { deferred } from "../../../../tests/HeldMetricsService";
import {
	answerTo,
	askedIn,
	type Question,
	questionIn,
} from "../../../../tests/timeAndBlockedServer";
import {
	useItemsInState,
	useNarrowedTimePerState,
	useTimePerStateCandidates,
} from "./useTimePerState";

const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const unit = { level: 1, number: 7, updatedAt: 1 };
const range = { from: "2026-09-22", to: "2026-09-30" };

const theServerAnswers = (
	reply: (question: Question) => Promise<unknown> = async (question) =>
		answerTo(question),
) =>
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => ({
		data: await reply(questionIn(config)),
		status: 200,
		statusText: "",
		headers: {},
		config,
	}));

const asked = () =>
	server.mock.calls.flatMap(([config]) => askedIn(questionIn(config)));

const withAClient = () => {
	const client = new QueryClient();
	return ({ children }: { children: ReactNode }) =>
		createElement(QueryClientProvider, { client }, children);
};

/** A list of one item, so a test can tell which bar it came from. */
const listOf = (question: Question, name: string) => {
	const answered = answerTo(question) as {
		data: {
			unit: { flowMetrics: { timeInState: { items: { item: object }[] } } };
		};
	};
	const list = answered.data.unit.flowMetrics.timeInState;
	list.items = [{ ...list.items[0], item: { ...list.items[0].item, name } }];
	return answered;
};

const openABar = (state: string | null) =>
	renderHook(
		(of: string | null) => useItemsInState(unit, range, of, undefined),
		{ initialProps: state, wrapper: withAClient() },
	);

beforeEach(() => {
	server.mockReset();
	theServerAnswers();
});

describe("The items behind a bar of time per state", () => {
	it("are asked for only once a bar is opened", async () => {
		const { result, rerender } = openABar(null);
		expect(server).not.toHaveBeenCalled();

		rerender("In Progress");

		await waitFor(() => expect(result.current.status).toBe("ready"));
		expect(asked()).toEqual([expect.objectContaining({ name: "timeInState" })]);
	});

	it("say that they could not be loaded", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		theServerAnswers(() => Promise.reject(new Error("the server is gone")));

		const { result } = openABar("Review");

		await waitFor(() => expect(result.current.status).toBe("error"));
		expect(result.current.items).toEqual([]);
	});

	it("are never those of the bar opened before", async () => {
		const first = deferred<unknown>();
		theServerAnswers((question) =>
			askedIn(question)[0].choices.state === "Review"
				? first.promise
				: Promise.resolve(listOf(question, "Of the second bar")),
		);
		const { result, rerender } = openABar("Review");

		rerender("In Progress");
		await waitFor(() => expect(result.current.status).toBe("ready"));
		await actAndSettle(() =>
			first.resolve(listOf(questionIn(server.mock.calls[0][0]), "Too late")),
		);

		expect(result.current.items.map(({ item }) => item.name)).toEqual([
			"Of the second bar",
		]);
	});
});

describe("Time per state narrowed to chosen items", () => {
	it("keeps the answer for every item drawn and rated, as not current, until the narrowed one is there", async () => {
		const narrowed = deferred<unknown>();
		const chosen = [10071];
		theServerAnswers((question) =>
			askedIn(question)[0].choices.itemIds
				? narrowed.promise
				: Promise.resolve(answerTo(question)),
		);
		const { result, rerender } = renderHook(
			(itemIds: number[] | undefined) =>
				useNarrowedTimePerState(unit, range, itemIds, null),
			{
				initialProps: undefined as number[] | undefined,
				wrapper: withAClient(),
			},
		);
		await waitFor(() => expect(result.current.status).toBe("ready"));
		const forEveryItem = result.current.every;
		expect(server).toHaveBeenCalledTimes(1);

		expect(forEveryItem?.states.map(({ medianDays }) => medianDays)).toContain(
			1,
		);

		rerender(chosen);

		expect(result.current.status).toBe("loading");
		expect(result.current.displayed).toEqual(forEveryItem);

		await waitFor(() => expect(server).toHaveBeenCalledTimes(2));
		await actAndSettle(() =>
			narrowed.resolve(answerTo(questionIn(server.mock.calls[1][0]))),
		);

		await waitFor(() => expect(result.current.status).toBe("ready"));
		expect(result.current.displayed?.states[0].totalDays).toBeCloseTo(5.04, 2);
		expect(result.current.every).toEqual(forEveryItem);
	});
});

describe("Time per state narrowed to a Cycle Time of the unit's own", () => {
	it("asks for the chosen items and the Cycle Time together and draws that answer", async () => {
		const chosen = [10071];
		const ofBoth = { states: [] };
		theServerAnswers((question) => {
			const { itemIds, definitionId } = askedIn(question)[0].choices;
			return Promise.resolve(
				itemIds && definitionId
					? { data: { unit: { flowMetrics: { timePerState: ofBoth } } } }
					: answerTo(question),
			);
		});
		const { result } = renderHook(
			() => useNarrowedTimePerState(unit, range, chosen, 4),
			{ wrapper: withAClient() },
		);

		await waitFor(() => expect(result.current.status).toBe("ready"));

		const narrowing = asked().filter(
			({ choices }) => choices.itemIds || choices.definitionId,
		);
		expect(narrowing.map(({ choices }) => choices)).toEqual([
			expect.objectContaining({ itemIds: chosen, definitionId: 4 }),
		]);
		expect(result.current.displayed).toEqual(ofBoth);
		expect(result.current.every?.states.length).toBeGreaterThan(0);
	});
});

describe("Time per state narrowed to items that cannot be loaded", () => {
	it("says so and keeps the answer for every item to rate by", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		theServerAnswers((question) =>
			askedIn(question)[0].choices.itemIds
				? Promise.reject(new Error("the server is gone"))
				: Promise.resolve(answerTo(question)),
		);
		const { result, rerender } = renderHook(
			(itemIds: number[] | undefined) =>
				useNarrowedTimePerState(unit, range, itemIds, null),
			{
				initialProps: undefined as number[] | undefined,
				wrapper: withAClient(),
			},
		);
		await waitFor(() => expect(result.current.status).toBe("ready"));
		const forEveryItem = result.current.every;

		rerender([10071]);

		await waitFor(() => expect(result.current.status).toBe("error"));
		expect(result.current.every).toEqual(forEveryItem);
	});
});

describe("The items the picker offers", () => {
	it("are asked for only once the picker is opened, and a failure leaves none", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		theServerAnswers(() => Promise.reject(new Error("the server is gone")));
		const { result, rerender } = renderHook(
			(isOpened: boolean) => useTimePerStateCandidates(unit, range, isOpened),
			{ initialProps: false, wrapper: withAClient() },
		);
		expect(server).not.toHaveBeenCalled();

		rerender(true);

		await waitFor(() => expect(result.current.isError).toBe(true));
		expect(result.current.data).toBeUndefined();
	});
});
