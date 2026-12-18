import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import { Portfolio } from "../models/Portfolio/Portfolio";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../tests/MockApiServiceProvider";
import { pageFreshQueryKey } from "./pageFreshQueryKey";
import { useUnitsOfLevelsQuery } from "./useUnitLists";

const aUnit = (id: number, name: string): Portfolio => {
	const unit = new Portfolio();
	unit.id = id;
	unit.name = name;
	return unit;
};

const UNITS_BY_LEVEL: Record<number, Portfolio[]> = {
	1: [aUnit(11, "Squad Alpha")],
	2: [aUnit(21, "Roadmap")],
	3: [aUnit(31, "Digital")],
};

const theListsOn = () => {
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	const services = createMockApiServiceContext({});
	const listUnits = vi.fn((level: number) =>
		Promise.resolve(UNITS_BY_LEVEL[level] ?? []),
	);
	services.unitService.listUnits =
		listUnits as typeof services.unitService.listUnits;
	const wrapper = ({ children }: { children: ReactNode }) => (
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider value={services}>
				{children}
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);
	return { queryClient, wrapper, listUnits };
};

// A read that was never asked stays pending and idle; one that was asked is fetching or has settled.
const neverAsked = (queryClient: QueryClient): boolean =>
	queryClient
		.getQueryCache()
		.findAll({ queryKey: pageFreshQueryKey(["units-of-level"]) })
		.every(
			(query) =>
				query.state.status === "pending" && query.state.fetchStatus === "idle",
		);

describe("The units of several levels at once", () => {
	it("asks each level and keys its units by level, each unit by its id and name", async () => {
		const { wrapper, listUnits } = theListsOn();

		const { result } = renderHook(() => useUnitsOfLevelsQuery([1, 3]), {
			wrapper,
		});

		await waitFor(() => expect(result.current.answer).toBeDefined());
		expect(listUnits.mock.calls.map(([level]) => level)).toEqual([1, 3]);
		expect([...(result.current.answer ?? new Map()).entries()]).toEqual([
			[1, [{ id: 11, name: "Squad Alpha" }]],
			[3, [{ id: 31, name: "Digital" }]],
		]);
	});

	it("answers another set of levels with that set's units, not with the units of the set asked before", async () => {
		const { wrapper } = theListsOn();
		const { result, rerender } = renderHook(
			({ levels }: { levels: number[] }) => useUnitsOfLevelsQuery(levels),
			{ wrapper, initialProps: { levels: [1] } },
		);
		await waitFor(() => expect(result.current.answer?.has(1)).toBe(true));

		rerender({ levels: [2] });

		await waitFor(() =>
			expect(result.current.answer?.get(2)).toEqual([
				{ id: 21, name: "Roadmap" },
			]),
		);
	});

	it("asks for nothing while the levels are not known", () => {
		const { queryClient, wrapper } = theListsOn();

		const { result } = renderHook(() => useUnitsOfLevelsQuery(undefined), {
			wrapper,
		});

		expect(result.current.answer).toBeUndefined();
		expect(neverAsked(queryClient)).toBe(true);
	});

	it("asks for nothing while its caller does not need the units yet", () => {
		const { queryClient, wrapper, listUnits } = theListsOn();

		renderHook(() => useUnitsOfLevelsQuery([1, 2], { enabled: false }), {
			wrapper,
		});

		expect(listUnits).not.toHaveBeenCalled();
		expect(neverAsked(queryClient)).toBe(true);
	});
});
