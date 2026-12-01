import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook } from "@testing-library/react";
import type React from "react";
import { describe, expect, it, vi } from "vitest";
import { pageFreshQueryKey } from "../../../hooks/pageFreshQueryKey";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { useLevelAboveChanges } from "./useLevelAboveChanges";

vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => vi.fn(),
}));

const portfolioListsAskedAgain = (invalidate: {
	mock: { calls: unknown[][] };
}): number =>
	invalidate.mock.calls.filter(
		(call) =>
			JSON.stringify(
				(call[0] as { queryKey?: unknown } | undefined)?.queryKey,
			) === JSON.stringify(pageFreshQueryKey(["portfolios"])),
	).length;

const theChanges = () => {
	const queryClient = new QueryClient();
	const invalidate = vi.spyOn(queryClient, "invalidateQueries");
	const levelService = createMockLevelService();
	const wrapper = ({ children }: { children: React.ReactNode }) => (
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					levelService,
					updateSubscriptionService: createMockUpdateSubscriptionService(),
				})}
			>
				<TerminologyProvider>{children}</TerminologyProvider>
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);
	const { result } = renderHook(() => useLevelAboveChanges(true, vi.fn()), {
		wrapper,
	});
	return { result, invalidate };
};

/** Removing or adding back the level above changes which Portfolios exist to show, so every Portfolio list asks again. */
describe("useLevelAboveChanges", () => {
	it("asks the Portfolios again after the level above is removed", async () => {
		const { result, invalidate } = theChanges();

		await act(() => result.current.removeTheLevel());

		expect(portfolioListsAskedAgain(invalidate)).toBe(1);
	});

	it("asks the Portfolios again after the level above is added back", async () => {
		const { result, invalidate } = theChanges();

		act(() => {
			result.current.adding?.add();
		});

		await vi.waitFor(() =>
			expect(portfolioListsAskedAgain(invalidate)).toBe(1),
		);
	});
});
