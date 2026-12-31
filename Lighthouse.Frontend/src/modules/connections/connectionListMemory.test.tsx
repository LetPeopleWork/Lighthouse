import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type React from "react";
import { describe, expect, it, vi } from "vitest";
import { ApiError } from "../../services/Api/ApiError";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../tests/MockApiServiceProvider";
import type { ConnectionsApi } from "./ConnectionsApi";
import {
	useConnections,
	useForgetConnections,
	useRefreshConnections,
} from "./index";

const stateWhenTheListAnswers = (
	answer: () => Promise<unknown>,
	queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	}),
) => {
	const connectionsApi = {
		getConnections: vi.fn(answer),
	} as unknown as ConnectionsApi;
	const wrapper = ({ children }: { children: React.ReactNode }) => (
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({ connectionsApi })}
			>
				{children}
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);
	return renderHook(() => useConnections(), { wrapper });
};

describe("useConnections", () => {
	it("is ready with the list once it arrives", async () => {
		const connection = { id: 1, name: "Jira" };
		const { result } = stateWhenTheListAnswers(() =>
			Promise.resolve([connection]),
		);

		await waitFor(() =>
			expect(result.current).toEqual({
				status: "ready",
				connections: [connection],
			}),
		);
	});

	it("is refused when the server answers 403", async () => {
		const { result } = stateWhenTheListAnswers(() =>
			Promise.reject(new ApiError(403, "Forbidden")),
		);

		await waitFor(() => expect(result.current).toEqual({ status: "refused" }));
	});

	it("has failed when the server answers with another error", async () => {
		const { result } = stateWhenTheListAnswers(() =>
			Promise.reject(new ApiError(500, "Server error")),
		);

		await waitFor(() => expect(result.current).toEqual({ status: "failed" }));
	});
});

describe("a page opened again", () => {
	it("shows the list as it is on the server now, also when the app remembers answers for longer", async () => {
		const queryClient = new QueryClient({
			defaultOptions: { queries: { staleTime: 5 * 60 * 1000 } },
		});
		queryClient.setQueryData(["connections"], [{ id: 1, name: "Jira" }]);
		const renamed = { id: 1, name: "Jira, renamed by a colleague" };

		const { result } = stateWhenTheListAnswers(
			() => Promise.resolve([renamed]),
			queryClient,
		);

		await waitFor(() =>
			expect(result.current).toEqual({
				status: "ready",
				connections: [renamed],
			}),
		);
	});
});

describe("a change to the connections", () => {
	const listAfter = (useChange: () => () => void) => {
		const queryClient = new QueryClient();
		queryClient.setQueryData(["connections"], ["a connection from before"]);
		const { result } = renderHook(useChange, {
			wrapper: ({ children }: { children: React.ReactNode }) => (
				<QueryClientProvider client={queryClient}>
					{children}
				</QueryClientProvider>
			),
		});
		result.current();
		return queryClient.getQueryState(["connections"]);
	};

	it("is followed by no list from before", () => {
		expect(listAfter(useForgetConnections)?.data).toBeUndefined();
	});

	it("that leaves the list's shape marks it as old and keeps it on screen", () => {
		const list = listAfter(useRefreshConnections);

		expect([list?.data, list?.isInvalidated]).toEqual([
			["a connection from before"],
			true,
		]);
	});
});
