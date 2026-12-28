import { renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import type { QueryProgress } from "../../../hooks/useMetricsQuery";
import {
	combineWidgetStatuses,
	type FetchKeyState,
	fetchKeyStateOf,
	useReportWidgetStatus,
	type WidgetStatus,
} from "./widgetStatus";

const onItsWay: QueryProgress = {
	isPending: true,
	isError: false,
	isPlaceholderData: false,
	data: undefined,
};
const showingThePreviousWindow: QueryProgress = {
	isPending: false,
	isError: false,
	isPlaceholderData: true,
	data: "the previous window's answer",
};
const failedQuery: QueryProgress = {
	isPending: false,
	isError: true,
	isPlaceholderData: false,
	data: undefined,
};
const failedAfterAnEarlierAnswer: QueryProgress = {
	...failedQuery,
	data: "the answer the chart last drew",
};
const answeredQuery: QueryProgress = {
	isPending: false,
	isError: false,
	isPlaceholderData: false,
	data: null,
};

function permutationsOf<T>(items: readonly T[]): T[][] {
	if (items.length <= 1) return [[...items]];
	return items.flatMap((item, index) =>
		permutationsOf([...items.slice(0, index), ...items.slice(index + 1)]).map(
			(rest) => [item, ...rest],
		),
	);
}

describe("a widget's status, from the things it waits on", () => {
	it.each<[readonly WidgetStatus[], WidgetStatus]>([
		[[], "ready"],
		[["ready", "ready"], "ready"],
		[["ready", "error"], "error"],
		[["error", "error"], "error"],
		[["loading", "ready"], "loading"],
		[["error", "loading"], "error"],
		[["loading", "error", "ready"], "error"],
	])("waiting on %j reads as %s", (statuses, expected) => {
		expect(combineWidgetStatuses(statuses)).toBe(expected);
	});

	it.each<[readonly WidgetStatus[], WidgetStatus]>([
		[["loading", "error", "ready"], "error"],
		[["loading", "ready", "ready"], "loading"],
	])(
		"reads the same whichever order %j are listed in",
		(statuses, expected) => {
			for (const order of permutationsOf(statuses)) {
				expect(combineWidgetStatuses(order)).toBe(expected);
			}
		},
	);
});

describe("one request's progress, as a chart sees it", () => {
	it.each<[string, readonly QueryProgress[], FetchKeyState["status"]]>([
		["on its way", [onItsWay], "loading"],
		[
			"still showing the previous window",
			[showingThePreviousWindow],
			"loading",
		],
		["failed", [failedQuery], "error"],
		["answered", [answeredQuery], "ready"],
		[
			"answered beside one still on its way",
			[answeredQuery, onItsWay],
			"loading",
		],
		["answered beside one that failed", [answeredQuery, failedQuery], "error"],
		["failed beside one still on its way", [failedQuery, onItsWay], "error"],
	])("a request %s reads as %s", (_label, queries, expected) => {
		expect(fetchKeyStateOf(queries, true).status).toBe(expected);
	});

	it("a request still showing the previous window has an older picture to dim", () => {
		expect(fetchKeyStateOf([showingThePreviousWindow], true).hasData).toBe(
			true,
		);
	});

	it("a request on its way for the first time has nothing to dim", () => {
		expect(fetchKeyStateOf([onItsWay], true).hasData).toBe(false);
	});

	it("a chart fed by two requests has nothing to dim while one of them has never answered", () => {
		expect(fetchKeyStateOf([answeredQuery, onItsWay], true).hasData).toBe(
			false,
		);
	});

	it("a request that fails before it ever answered holds nothing", () => {
		expect(fetchKeyStateOf([failedQuery], true)).toEqual({
			status: "error",
			hasData: false,
		});
	});

	it("a request that fails after an earlier answer still holds that answer while it reads as failed", () => {
		expect(fetchKeyStateOf([failedAfterAnEarlierAnswer], true)).toEqual({
			status: "error",
			hasData: true,
		});
	});

	it.each<[string, QueryProgress]>([
		["on its way", onItsWay],
		["showing the previous window", showingThePreviousWindow],
		["failed", failedQuery],
		["answered", answeredQuery],
	])(
		"something this kind of owner never asks for is ready, even when its request reads %s",
		(_label, progress) => {
			expect(fetchKeyStateOf([progress], false).status).toBe("ready");
		},
	);
});

describe("a chart that fetches for itself", () => {
	it("reports nothing, and breaks nothing, when it is drawn outside a dashboard frame", () => {
		expect(() =>
			renderHook(() => useReportWidgetStatus("loading")),
		).not.toThrow();
	});
});
