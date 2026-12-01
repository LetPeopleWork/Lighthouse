import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor, within } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockRbacService,
	createMockTerminologyService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import Header from "./Header";

vi.mock("../../../hooks/useUpdateAll", () => ({
	useUpdateAll: () => ({
		handleUpdateAll: vi.fn(),
		globalUpdateStatus: { hasActiveUpdates: false, activeCount: 0 },
		isLoading: false,
		hasError: false,
	}),
}));

// With the Teams only there are no Features, so the navigation offers Overview and Reports and nothing in between.
describe("Header with the Teams only", () => {
	it("offers Overview and Reports only once the levels are known to be one", async () => {
		const levelService = createMockLevelService();
		levelService.getLevels = vi.fn().mockResolvedValue([
			{
				level: "Team",
				ordinal: 1,
				unitSingular: "Team",
				unitPlural: "Teams",
				itemSingular: "Work Item",
				itemPlural: "Work Items",
				unitCount: 2,
			},
		]);
		const apiContext = createMockApiServiceContext({
			levelService,
			rbacService: createMockRbacService(),
			terminologyService: createMockTerminologyService(),
			updateSubscriptionService: createMockUpdateSubscriptionService(),
		});
		render(
			<QueryClientProvider
				client={
					new QueryClient({ defaultOptions: { queries: { retry: false } } })
				}
			>
				<ApiServiceContext.Provider value={apiContext}>
					<TerminologyProvider>
						<MemoryRouter>
							<Header />
						</MemoryRouter>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</QueryClientProvider>,
		);
		const navigationLabels = () =>
			within(screen.getByTestId("main-navigation"))
				.getAllByRole("link")
				.map((link) => link.textContent);

		await waitFor(() => {
			expect(navigationLabels()).toEqual(["Overview", "Reports"]);
		});
	});
});
