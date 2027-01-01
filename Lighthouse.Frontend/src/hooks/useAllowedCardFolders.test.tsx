import {
	onlineManager,
	QueryClient,
	QueryClientProvider,
} from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, expect, it } from "vitest";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
} from "../tests/MockApiServiceProvider";
import { useAllowedCardFolders } from "./useAllowedCardFolders";

const wrapperWith = (
	connectionsApi: ReturnType<typeof createMockConnectionsApi>,
) => {
	const services = createMockApiServiceContext({ connectionsApi });
	const queryClient = new QueryClient();
	return ({ children }: { children: ReactNode }) => (
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider value={services}>
				{children}
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);
};

afterEach(() => onlineManager.setOnline(true));

it("does not show the list of the last visit while it is asked again", async () => {
	const connectionsApi = createMockConnectionsApi();
	connectionsApi.getAllowedCardFolders
		.mockResolvedValueOnce(["/storage/old"])
		.mockReturnValueOnce(new Promise(() => undefined));
	const wrapper = wrapperWith(connectionsApi);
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

it("is not ready while the browser is offline and nothing was asked yet", () => {
	onlineManager.setOnline(false);

	const { result } = renderHook(useAllowedCardFolders, {
		wrapper: wrapperWith(createMockConnectionsApi()),
	});

	expect(result.current.list).toEqual({ status: "loading" });
});
