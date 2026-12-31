import {
	focusManager,
	onlineManager,
	QueryClient,
	QueryClientProvider,
} from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import type React from "react";
import { expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import type { ConnectionsApi } from "../ConnectionsApi";
import { useConnectionWriteBackMappings } from "./useConnectionWriteBackMappings";

it("keeps the list it has when the window or the server comes back", async () => {
	const getWriteBackMappings = vi.fn(async () => ({
		mappings: [],
		concurrencyToken: "v1",
	}));
	const connectionsApi = {
		getWriteBackMappings,
	} as unknown as ConnectionsApi;
	const queryClient = new QueryClient();
	// Without a mounted client the two events below would be heard by nobody.
	queryClient.mount();
	const { result } = renderHook(() => useConnectionWriteBackMappings(1), {
		wrapper: ({ children }: { children: React.ReactNode }) => (
			<QueryClientProvider client={queryClient}>
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({ connectionsApi })}
				>
					{children}
				</ApiServiceContext.Provider>
			</QueryClientProvider>
		),
	});
	await waitFor(() => expect(result.current.data).toBeDefined());

	await act(async () => {
		focusManager.setFocused(false);
		focusManager.setFocused(true);
		onlineManager.setOnline(false);
		onlineManager.setOnline(true);
		await new Promise((done) => setTimeout(done, 10));
	});
	focusManager.setFocused(undefined);
	queryClient.unmount();

	expect(getWriteBackMappings).toHaveBeenCalledTimes(1);
});
