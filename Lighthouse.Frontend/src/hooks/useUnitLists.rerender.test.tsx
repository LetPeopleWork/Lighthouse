import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockUnitService,
} from "../tests/MockApiServiceProvider";
import { usePortfoliosQuery, useTeamsLoader } from "./useUnitLists";

const serviceAnswering = (answer: unknown[]) => {
	const unitService = createMockUnitService();
	unitService.listUnits = vi.fn().mockResolvedValue(answer);
	return unitService;
};

const withServices =
	(
		unitService: ReturnType<typeof createMockUnitService>,
		client: QueryClient,
	) =>
	({ children }: { children: ReactNode }) => (
		<QueryClientProvider client={client}>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({ unitService })}
			>
				{children}
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);

describe("shared unit lists follow the unit service they are given", () => {
	it("asks the current unit service for the leaf units when the service changes before the first ask", async () => {
		const client = new QueryClient();
		const first = serviceAnswering([]);
		const second = serviceAnswering([]);
		const { result, rerender } = renderHook(() => useTeamsLoader(), {
			wrapper: withServices(first, client),
		});
		const loader = result.current;
		expect(loader).toBeTypeOf("function");

		const { result: later } = renderHook(() => useTeamsLoader(), {
			wrapper: withServices(second, client),
		});
		await later.current();
		rerender();

		expect(second.listUnits).toHaveBeenCalledTimes(1);
		expect(first.listUnits).not.toHaveBeenCalled();
	});

	it("asks the unit service it has at the time of the ask for the upper units", async () => {
		const client = new QueryClient();
		const first = serviceAnswering([]);
		const second = serviceAnswering([]);
		let current = first;
		const { rerender } = renderHook(
			({ enabled }: { enabled: boolean }) => usePortfoliosQuery({ enabled }),
			{
				initialProps: { enabled: false },
				wrapper: ({ children }: { children: ReactNode }) =>
					withServices(current, client)({ children }),
			},
		);
		current = second;
		rerender({ enabled: true });

		await waitFor(() => expect(second.listUnits).toHaveBeenCalledTimes(1));
		expect(first.listUnits).not.toHaveBeenCalled();
	});
});
