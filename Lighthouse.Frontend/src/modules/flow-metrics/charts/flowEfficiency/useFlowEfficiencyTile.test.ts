import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { createElement, type ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import { answerTo, questionIn } from "../../../../tests/timeAndBlockedServer";
import sample from "../../samples/time-and-blocked-answers.json";
import { useFlowEfficiencyTile } from "./useFlowEfficiencyTile";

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
};
const range = { from: "2026-09-22", to: "2026-09-30" };

async function theTileFor(flowEfficiency: object) {
	const { flowMetrics } = sample.leafUnit;
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => ({
		data: answerTo(questionIn(config), {
			...sample.leafUnit,
			flowMetrics: {
				...flowMetrics,
				flowEfficiency: { ...flowMetrics.flowEfficiency, ...flowEfficiency },
			},
		}),
		status: 200,
		statusText: "",
		headers: {},
		config,
	}));
	const client = new QueryClient();
	const { result } = renderHook(() => useFlowEfficiencyTile(unit, range), {
		wrapper: ({ children }: { children: ReactNode }) =>
			createElement(QueryClientProvider, { client }, children),
	});
	await waitFor(() => expect(result.current.status).toBe("ready"));
	return result.current;
}

describe("The flow efficiency tile", () => {
	it("asks for wait states in settings, in red, while there are none", async () => {
		const tile = await theTileFor({
			isConfigured: false,
			hasDataInScope: false,
		});

		expect(tile.header?.ragStatus).toBe("red");
		expect(tile.header?.tipText).toMatch(/wait states in settings/i);
	});

	it("is ready, drawn and unrated when there is nothing in the range", async () => {
		const tile = await theTileFor({ hasDataInScope: false });

		expect(tile.body).toBeTruthy();
		expect(tile.header).toBeUndefined();
	});

	it("has something to dim only once its answer is there", async () => {
		server.mockImplementation(() => new Promise(() => {}));
		const { result } = renderHook(() => useFlowEfficiencyTile(unit, range), {
			wrapper: ({ children }: { children: ReactNode }) =>
				createElement(
					QueryClientProvider,
					{ client: new QueryClient() },
					children,
				),
		});
		expect(result.current.hasContentToDim).toBe(false);

		expect((await theTileFor({})).hasContentToDim).toBe(true);
	});

	it("is rated by its efficiency", async () => {
		const tile = await theTileFor({ efficiencyPercent: 5 });

		expect(tile.header?.ragStatus).toBe("red");
	});
});
