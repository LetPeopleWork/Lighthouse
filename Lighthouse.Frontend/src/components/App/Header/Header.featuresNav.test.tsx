import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor, within } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import type { ITerminology } from "../../../models/Terminology";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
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

// A third way in, before the Settings menu, named after the items right above the Teams in this instance's words.
const renderHeaderWhereFeaturesAreCalled = (featuresTerm: string) => {
	const terminology: ITerminology[] = [
		{
			id: 1,
			key: TERMINOLOGY_KEYS.FEATURES,
			defaultValue: "Features",
			value: featuresTerm,
			description: "Term used for multiple features",
		},
	];

	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi.fn().mockResolvedValue(terminology);

	const levelService = createMockLevelService();
	levelService.getLevels = vi.fn().mockResolvedValue([
		{
			level: 1,
			ordinal: 1,
			unitSingular: "Team",
			unitPlural: "Teams",
			itemSingular: "Work Item",
			itemPlural: "Work Items",
			unitCount: 1,
		},
		{
			level: 2,
			ordinal: 2,
			unitSingular: "Portfolio",
			unitPlural: "Portfolios",
			itemSingular: featuresTerm.replace(/s$/, ""),
			itemPlural: featuresTerm,
			unitCount: 1,
		},
		{
			level: 3,
			ordinal: 3,
			unitSingular: "Strategy",
			unitPlural: "Strategies",
			itemSingular: "Initiative",
			itemPlural: "Initiatives",
			unitCount: 1,
		},
	]);

	const apiContext = createMockApiServiceContext({
		levelService,
		rbacService: createMockRbacService(),
		terminologyService,
		updateSubscriptionService: createMockUpdateSubscriptionService(),
	});

	return render(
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
};

describe("Header — the way in to the ranking of the items right above the Teams", () => {
	it("offers a third way in beside Overview and Reports", async () => {
		renderHeaderWhereFeaturesAreCalled("Features");

		await waitFor(() => {
			expect(
				screen.getAllByRole("link", { name: "Features Ranking" }).length,
			).toBeGreaterThan(0);
		});
	});

	it("sits between Overview and Reports", async () => {
		renderHeaderWhereFeaturesAreCalled("Features");

		await waitFor(() => {
			expect(
				screen.getAllByRole("link", { name: "Features Ranking" }).length,
			).toBeGreaterThan(0);
		});

		const navigationLabels = within(screen.getByTestId("main-navigation"))
			.getAllByRole("link")
			.map((link) => link.textContent);

		expect(navigationLabels).toEqual([
			"Overview",
			"Features Ranking",
			"Reports",
		]);
	});

	it("leads to the Features view", async () => {
		renderHeaderWhereFeaturesAreCalled("Features");

		await waitFor(() => {
			expect(
				screen.getAllByRole("link", { name: "Features Ranking" })[0],
			).toHaveAttribute("href", "/features");
		});
	});

	it("reads as the ranking of the items right above the Teams in this instance's words", async () => {
		renderHeaderWhereFeaturesAreCalled("Epics");

		await waitFor(() => {
			expect(
				screen.getAllByRole("link", { name: "Epics Ranking" }).length,
			).toBeGreaterThan(0);
		});
		expect(screen.queryByRole("link", { name: "Epics" })).toBeNull();
		expect(screen.queryByRole("link", { name: /Initiatives/ })).toBeNull();
	});
});
