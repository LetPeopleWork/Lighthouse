import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { expect, it } from "vitest";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
} from "../tests/MockApiServiceProvider";
import { useAllowedCardFolders } from "./useAllowedCardFolders";

it("does not show the list of the last visit while it is asked again", async () => {
	const connectionsApi = createMockConnectionsApi();
	connectionsApi.getAllowedCardFolders
		.mockResolvedValueOnce(["/storage/old"])
		.mockReturnValueOnce(new Promise(() => undefined));
	const services = createMockApiServiceContext({ connectionsApi });
	const queryClient = new QueryClient();
	const wrapper = ({ children }: { children: ReactNode }) => (
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider value={services}>
				{children}
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);
	const firstVisit = renderHook(useAllowedCardFolders, { wrapper });
	await waitFor(() =>
		expect(firstVisit.result.current.list).toEqual({
			status: "ready",
			folders: ["/storage/old"],
		}),
	);
	firstVisit.unmount();

	const secondVisit = renderHook(useAllowedCardFolders, { wrapper });

	expect(secondVisit.result.current.list).toEqual({ status: "loading" });
});
