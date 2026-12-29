import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import { createElement, type ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import type { PrintReadPort } from "./printReadPort";
import { useOwnerName } from "./useOwnerName";

describe("the name of the unit a printed report belongs to", () => {
	// Waiting for the name of a unit deleted since the report was opened would never end.
	it("is a failed read when the unit is gone", async () => {
		const reads = {
			getUnit: vi.fn().mockResolvedValue(null),
		} as unknown as PrintReadPort;
		const cache = new QueryClient({
			defaultOptions: { queries: { retry: false } },
		});

		const { result } = renderHook(
			() => useOwnerName({ level: 1, id: 7 }, reads),
			{
				wrapper: ({ children }: { children: ReactNode }) =>
					createElement(QueryClientProvider, { client: cache }, children),
			},
		);

		await waitFor(() => expect(result.current.isFetching).toBe(false));
		expect(result.current.error).toEqual(
			new Error("The unit 7 on level 1 was not found"),
		);
	});
});
