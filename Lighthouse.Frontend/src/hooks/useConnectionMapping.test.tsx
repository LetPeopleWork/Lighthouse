import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import type { UnitLevel } from "../models/Mapping/UnitLevel";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../tests/MockApiServiceProvider";
import {
	useConnectionMapping,
	useMappedTypesLoader,
} from "./useConnectionMapping";

const theMapping = {
	connectionId: 7,
	usesItemTypes: true,
	version: "v1",
	levels: [
		{
			level: "Team",
			unitCount: 1,
			types: [{ name: "Story", onBothLevels: false }],
		},
		{
			level: "Portfolio",
			unitCount: 1,
			types: [{ name: "Epic", onBothLevels: false }],
		},
	],
};

const withTheMapping = () => {
	const getMapping = vi.fn().mockResolvedValue(theMapping);
	const context = createMockApiServiceContext({
		connectionMappingService: { getMapping },
	});
	const client = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	const wrapper = ({ children }: { children: ReactNode }) => (
		<QueryClientProvider client={client}>
			<ApiServiceContext.Provider value={context}>
				{children}
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);
	return { getMapping, wrapper };
};

describe("useConnectionMapping", () => {
	it("asks for nothing while there is no connection", async () => {
		const { getMapping, wrapper } = withTheMapping();

		renderHook(() => useConnectionMapping(undefined), { wrapper });
		await new Promise((resolve) => setTimeout(resolve, 20));

		expect(getMapping).not.toHaveBeenCalled();
	});

	it("reads the mapping of the chosen connection", async () => {
		const { getMapping, wrapper } = withTheMapping();

		renderHook(() => useConnectionMapping(7), { wrapper });

		await waitFor(() => expect(getMapping).toHaveBeenCalledWith(7));
	});
});

describe("useMappedTypesLoader", () => {
	it("answers the names on the level the form asks for now", async () => {
		const { wrapper } = withTheMapping();
		const { result, rerender } = renderHook(
			({ level }: { level: UnitLevel }) => useMappedTypesLoader(level),
			{ wrapper, initialProps: { level: "Team" as UnitLevel } },
		);
		expect(await result.current(7)).toEqual(["Story"]);

		rerender({ level: "Portfolio" as UnitLevel });

		expect(await result.current(7)).toEqual(["Epic"]);
	});
});
