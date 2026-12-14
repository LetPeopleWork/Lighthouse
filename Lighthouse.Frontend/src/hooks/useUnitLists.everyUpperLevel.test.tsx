import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import type { UpperLevelOfList } from "../models/Mapping/UnitLevel";
import { Portfolio } from "../models/Portfolio/Portfolio";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../tests/MockApiServiceProvider";
import { pageFreshQueryKey } from "./pageFreshQueryKey";
import { useUnitsOfLevelQuery } from "./useUnitLists";

const anUpperUnitNamed = (name: string): Portfolio => {
	const unit = new Portfolio();
	unit.name = name;
	return unit;
};

const theListsOn = () => {
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	const services = createMockApiServiceContext({});
	services.unitService.listUnits = vi.fn((level: number) =>
		Promise.resolve([anUpperUnitNamed(`Unit on level ${level}`)]),
	) as typeof services.unitService.listUnits;
	const wrapper = ({ children }: { children: ReactNode }) => (
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider value={services}>
				{children}
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);
	return { queryClient, wrapper };
};

describe("The units of every level above the Teams", () => {
	it.each([2, 3, 10])(
		"keeps the list of level %i under the same kind of key as every other upper level",
		async (level) => {
			const { queryClient, wrapper } = theListsOn();

			const { result } = renderHook(
				() => useUnitsOfLevelQuery(level as UpperLevelOfList),
				{ wrapper },
			);

			await waitFor(() => expect(result.current.answer).toBeDefined());
			expect(
				queryClient.getQueryData(pageFreshQueryKey(["units-of-level", level])),
			).toMatchObject({
				answer: [{ name: `Unit on level ${level}` }],
			});
		},
	);
});
