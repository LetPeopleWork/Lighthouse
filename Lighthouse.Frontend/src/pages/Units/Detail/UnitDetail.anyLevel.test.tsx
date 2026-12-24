import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import { Suspense } from "react";
import { MemoryRouter, Route, Routes } from "react-router";
import { beforeAll, describe, expect, it, vi } from "vitest";
import { Feature } from "../../../models/Feature";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IUnitService } from "../../../services/Api/UnitService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockRbacService,
	createMockUnitService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import UnitDetail from "./UnitDetail";

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		canUpdatePortfolioData: true,
		maxPortfoliosWithoutPremium: 1,
		status: "ready",
	}),
}));

vi.mock("../../Portfolios/Detail/UpperUnitForecastView", () => ({
	default: ({ upperUnit }: { upperUnit: Portfolio }) => (
		<ul aria-label="items of the unit">
			{upperUnit.features.map((item) => (
				<li key={item.id}>{item.name}</li>
			))}
		</ul>
	),
}));
vi.mock("../../Portfolios/Detail/UpperUnitDeliveryView", () => ({
	default: () => <div>deliveries tab</div>,
}));
vi.mock("../../Portfolios/Detail/PortfolioMetricsView", () => ({
	default: () => <div>metrics tab</div>,
}));
vi.mock(
	"../../../components/Common/ProjectSettings/ModifyUpperUnitSettings",
	() => ({ default: () => <div>settings form</div> }),
);
vi.mock("../../../modules/reports/unit/ReportsTab", () => ({
	default: () => <div>reports tab</div>,
}));

const A_PROGRAM = 12;

const anItem = (id: number, name: string): Feature => {
	const item = new Feature();
	item.id = id;
	item.name = name;
	return item;
};

const digital = (): Portfolio => {
	const unit = new Portfolio();
	unit.id = A_PROGRAM;
	unit.name = "Digital";
	unit.features = [anItem(1, "Portal"), anItem(2, "Archive")];
	return unit;
};

type UnitRead = () => Promise<Portfolio>;

/** The unit service answers for a unit on level 3 only, so a page that reads the unit on another level finds none. */
const openTheUnitPage = (address: string, read: UnitRead) => {
	const unitService: IUnitService = {
		...createMockUnitService(),
		getUnit: vi.fn((level: number) =>
			level === 3 ? read() : Promise.resolve(null),
		) as unknown as IUnitService["getUnit"],
		getUnitSettings: vi.fn((level: number) =>
			level === 3
				? Promise.resolve({ id: A_PROGRAM, name: "Digital" })
				: Promise.reject(new Error("no such unit on this level")),
		) as unknown as IUnitService["getUnitSettings"],
		listUnits: vi
			.fn()
			.mockResolvedValue([]) as unknown as IUnitService["listUnits"],
	};
	const updateSubscriptionService = createMockUpdateSubscriptionService();
	updateSubscriptionService.subscribeToFeatureUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.unsubscribeFromFeatureUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.subscribeToForecastUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.unsubscribeFromForecastUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.getUpdateStatus = vi.fn().mockResolvedValue(null);
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	render(
		<QueryClientProvider client={queryClient}>
			<MemoryRouter initialEntries={[address]}>
				<ApiServiceContext.Provider
					value={{
						...createMockApiServiceContext({
							rbacService: createMockRbacService(),
							updateSubscriptionService,
						}),
						unitService,
					}}
				>
					<TerminologyProvider>
						<Suspense fallback={null}>
							<Routes>
								<Route path="/" element={<div>overview</div>} />
								<Route
									path="/levels/:level/units/:unit/:tab?"
									element={<UnitDetail />}
								/>
							</Routes>
						</Suspense>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</QueryClientProvider>,
	);
};

/**
 * The page of a unit on a level above the Portfolios is the page of every upper unit: it reads the unit on the
 * level of its address and shows its items. While the unit is on its way it shows a spinner, and when the unit
 * could not be loaded it says so, never an empty list.
 */
describe("UnitDetail on a level above the Portfolios", () => {
	beforeAll(async () => {
		await import("../../Portfolios/Detail/UpperUnitDetail");
	}, 30000);

	it("shows a Program and its items on the page of every upper unit", async () => {
		openTheUnitPage(`/levels/3/units/${A_PROGRAM}`, () =>
			Promise.resolve(digital()),
		);

		const items = await screen.findByRole("list", {
			name: "items of the unit",
		});
		expect(items).toHaveTextContent("Portal");
		expect(items).toHaveTextContent("Archive");
		expect(screen.getAllByText(/Digital/).length).toBeGreaterThan(0);
		expect(screen.queryByText("overview")).not.toBeInTheDocument();
	});

	it("shows a spinner while the Program is on its way", async () => {
		openTheUnitPage(
			`/levels/3/units/${A_PROGRAM}`,
			() => new Promise(() => {}),
		);

		expect(
			await screen.findByTestId("loading-animation-progress-indicator"),
		).toBeInTheDocument();
		expect(screen.queryByText("overview")).not.toBeInTheDocument();
	});

	it("says the Program could not be loaded, never an empty list", async () => {
		openTheUnitPage(`/levels/3/units/${A_PROGRAM}`, () =>
			Promise.reject(new Error("refused")),
		);

		expect(
			await screen.findByTestId("loading-animation-error-message"),
		).toBeInTheDocument();
		expect(
			screen.queryByRole("list", { name: "items of the unit" }),
		).not.toBeInTheDocument();
		expect(
			screen.queryByTestId("portfolio-no-access-alert"),
		).not.toBeInTheDocument();
	});
});
