import {
	QueryClient,
	QueryClientProvider,
	QueryObserver,
} from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import { createElement, type ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import { useAskAgain } from "./useAskAgain";

describe("Asking again what failed", () => {
	it("leaves alone what failed for another unit, and what is no flow metric", async () => {
		const queryClient = new QueryClient({
			defaultOptions: { queries: { retry: false } },
		});
		const failingReadOf = (
			unit: { level: number; number: number },
			about = "flowMetrics",
		) => {
			const ask = vi.fn().mockRejectedValue(new Error("the server is gone"));
			new QueryObserver(queryClient, {
				queryKey: [about, "throughput", unit],
				queryFn: ask,
			}).subscribe(() => undefined);
			return ask;
		};
		const own = failingReadOf({ level: 1, number: 7 });
		const ofAnotherNumber = failingReadOf({ level: 1, number: 8 });
		const ofAnotherLevel = failingReadOf({ level: 2, number: 7 });
		const noFlowMetric = failingReadOf({ level: 1, number: 7 }, "forecast");
		await waitFor(() =>
			expect(
				queryClient
					.getQueryCache()
					.getAll()
					.map(({ state }) => state.status),
			).toEqual(["error", "error", "error", "error"]),
		);
		const { result } = renderHook(() => useAskAgain({ level: 1, number: 7 }), {
			wrapper: ({ children }: { children: ReactNode }) =>
				createElement(QueryClientProvider, { client: queryClient }, children),
		});

		act(() => result.current());

		await waitFor(() => expect(own).toHaveBeenCalledTimes(2));
		expect(ofAnotherNumber).toHaveBeenCalledOnce();
		expect(ofAnotherLevel).toHaveBeenCalledOnce();
		expect(noFlowMetric).toHaveBeenCalledOnce();
		queryClient.clear();
	});
});
