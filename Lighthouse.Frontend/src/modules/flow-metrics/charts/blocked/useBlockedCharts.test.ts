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
	questionIn,
} from "../../../../tests/timeAndBlockedServer";
import sample from "../../samples/time-and-blocked-answers.json";
import { useBlockedOverTimeChart, useBlockedTile } from "./useBlockedCharts";

const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const unit = {
	level: 1,
	number: 7,
	updatedAt: 1,
	itemsWord: "Work Items",
	hasThroughputFilter: false,
	wipLimit: undefined,
	hasBlockedConfig: true,
	blockedStalenessThresholdDays: 2,
};
const range = { from: "2026-09-22", to: "2026-09-30" };

const { flowMetricsOn } = sample.leafUnit;
const blockedLongAgo = {
	...sample.leafUnit,
	flowMetricsOn: {
		...flowMetricsOn,
		blockedItems: flowMetricsOn.blockedItems.map((item) => ({
			...item,
			blockedSince: "2026-01-05T00:00:00Z",
		})),
	},
};

const heldItems = deferred<void>();

beforeEach(() => {
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const question = questionIn(config);
		if (askedIn(question)[0].name === "blockedItems") await heldItems.promise;
		return {
			data: answerTo(question, blockedLongAgo),
			status: 200,
			statusText: "",
			headers: {},
			config,
		};
	});
});

const drawn = <T>(chart: () => T) => {
	const client = new QueryClient();
	return renderHook(chart, {
		wrapper: ({ children }: { children: ReactNode }) =>
			createElement(QueryClientProvider, { client }, children),
	}).result;
};

describe("The blocked tile and the blocked history", () => {
	it("draw nothing before the blocked items are there, then count, title and rate them", async () => {
		// One cache for both, so the trend of the tile says that the counts of the history are there too.
		const charts = drawn(() => ({
			tile: useBlockedTile(unit, range),
			history: useBlockedOverTimeChart(unit, range),
		}));
		await waitFor(() => expect(charts.current.tile.trend).toBeDefined());

		expect(charts.current.tile.hasContentToDim).toBe(false);
		expect(charts.current.history.hasContentToDim).toBe(false);
		expect(charts.current.history.body).toBeFalsy();

		await actAndSettle(() => heldItems.resolve());
		await waitFor(() => expect(charts.current.history.status).toBe("ready"));
		await waitFor(() => expect(charts.current.tile.status).toBe("ready"));

		expect(charts.current.tile.hasContentToDim).toBe(true);
		expect(charts.current.history.hasContentToDim).toBe(true);
		expect(flowMetricsOn.blockedItems.length).toBeGreaterThan(1);
		expect(charts.current.tile.header?.tipText).toMatch(
			new RegExp(`^${flowMetricsOn.blockedItems.length} Blocked Work Items`),
		);
		expect(charts.current.tile.viewData?.title).toBe("Blocked Work Items");
		expect(charts.current.history.header?.tipText).toContain("past the 2-day");
	});
});
