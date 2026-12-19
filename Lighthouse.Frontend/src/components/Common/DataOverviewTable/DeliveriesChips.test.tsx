import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { Delivery } from "../../../models/Delivery";
import { LEVEL_ABOVE_THE_LEAF_UNITS } from "../../../models/Mapping/UnitLevel";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockDeliveryService,
} from "../../../tests/MockApiServiceProvider";
import { certainColor, riskyColor } from "../../../utils/theme/colors";
import { DeliveriesChips } from "./DeliveriesChips";

const mockDeliveryService = {
	...createMockDeliveryService(),
	getByUpperUnit: vi.fn(),
};

const mockApiServiceContext = createMockApiServiceContext({
	deliveryService: mockDeliveryService,
});

const renderWithProviders = (component: React.ReactElement) => {
	const queryClient = new QueryClient({
		defaultOptions: {
			queries: { retry: false },
			mutations: { retry: false },
		},
	});

	const withProviders = (child: React.ReactElement) => (
		<MemoryRouter>
			<QueryClientProvider client={queryClient}>
				<ApiServiceContext.Provider value={mockApiServiceContext}>
					<TerminologyProvider>{child}</TerminologyProvider>
				</ApiServiceContext.Provider>
			</QueryClientProvider>
		</MemoryRouter>
	);

	const rendered = render(withProviders(component));
	return {
		...rendered,
		/** Renders again under the same cache, so a query key that lost its id would answer from the old entry. */
		rerender: (next: React.ReactElement) =>
			rendered.rerender(withProviders(next)),
	};
};

const getMockDelivery = (overrides?: Partial<Delivery>): Delivery => {
	const baseDelivery = {
		id: 1,
		name: "Q1 Release",
		date: "2025-03-31T00:00:00Z",
		portfolioId: 100,
		features: [1, 2, 3],
		likelihoodPercentage: 75,
		progress: 50,
		remainingWork: 25,
		totalWork: 100,
		featureLikelihoods: [],
		getFormattedDate: () => "3/31/2025",
		getFeatureCount: () => 3,
		getLikelihoodLevel: () => "likely" as const,
		getFeatureLikelihood: () => 0,
	};

	return { ...baseDelivery, ...overrides } as Delivery;
};

describe("DeliveriesChips", () => {
	beforeEach(() => {
		vi.clearAllMocks();
	});

	it("should display no deliveries message when portfolio has no deliveries", async () => {
		mockDeliveryService.getByUpperUnit.mockResolvedValue({
			active: [],
			archived: [],
		});

		renderWithProviders(
			<DeliveriesChips upperUnitId={1} level={LEVEL_ABOVE_THE_LEAF_UNITS} />,
		);

		await waitFor(() => {
			expect(screen.getByText("No Deliveries")).toBeInTheDocument();
		});

		expect(mockDeliveryService.getByUpperUnit).toHaveBeenCalledWith(1);
	});

	it("should display delivery chips when portfolio has deliveries", async () => {
		const mockDeliveries = [
			getMockDelivery({
				id: 1,
				name: "Q1 Release",
				likelihoodPercentage: 75,
				portfolioId: 100,
			}),
			getMockDelivery({
				id: 2,
				name: "Q2 Release",
				likelihoodPercentage: 90,
				portfolioId: 100,
			}),
		];

		mockDeliveryService.getByUpperUnit.mockResolvedValue({
			active: mockDeliveries,
			archived: [],
		});

		renderWithProviders(
			<DeliveriesChips upperUnitId={100} level={LEVEL_ABOVE_THE_LEAF_UNITS} />,
		);

		await waitFor(() => {
			expect(
				screen.getByText(/Q1 Release.*3 Features.*All Features: 75%/),
			).toBeInTheDocument();
			expect(
				screen.getByText(/Q2 Release.*3 Features.*All Features: 90%/),
			).toBeInTheDocument();
		});

		expect(mockDeliveryService.getByUpperUnit).toHaveBeenCalledWith(100);
	});

	it("should navigate to portfolio deliveries page when chip is clicked", async () => {
		const mockDeliveries = [
			getMockDelivery({
				id: 1,
				name: "Q1 Release",
				portfolioId: 100,
			}),
		];

		mockDeliveryService.getByUpperUnit.mockResolvedValue({
			active: mockDeliveries,
			archived: [],
		});

		renderWithProviders(<DeliveriesChips upperUnitId={100} level={2} />);

		await waitFor(() => {
			expect(
				screen.getByText(/Q1 Release.*3 Features.*All Features: 75%/),
			).toBeInTheDocument();
		});

		const chipLink = screen.getByRole("link");
		expect(chipLink).toHaveAttribute("href", "/levels/2/units/100/deliveries");
	});

	it("takes the reader to the Deliveries of a unit on its own level, from every chip and from the more link", async () => {
		mockDeliveryService.getByUpperUnit.mockResolvedValue({
			active: [
				getMockDelivery({ id: 1, name: "Q1 Release", portfolioId: 300 }),
				getMockDelivery({ id: 2, name: "Q2 Release", portfolioId: 300 }),
				getMockDelivery({ id: 3, name: "Q3 Release", portfolioId: 300 }),
			],
			archived: [],
		});

		renderWithProviders(<DeliveriesChips upperUnitId={300} level={3} />);

		expect(await screen.findByText("+1 more")).toBeInTheDocument();
		const links = screen.getAllByRole("link");
		expect(links).toHaveLength(3);
		for (const link of links) {
			expect(link).toHaveAttribute("href", "/levels/3/units/300/deliveries");
		}
	});

	it("colours each chip by how likely its Delivery is", async () => {
		const mockDeliveries = [
			getMockDelivery({
				id: 1,
				name: "Risky Delivery",
				likelihoodPercentage: 30,
				portfolioId: 100,
			}),
			getMockDelivery({
				id: 4,
				name: "Certain Delivery",
				likelihoodPercentage: 95,
				portfolioId: 100,
			}),
		];

		mockDeliveryService.getByUpperUnit.mockResolvedValue({
			active: mockDeliveries,
			archived: [],
		});

		renderWithProviders(
			<DeliveriesChips upperUnitId={100} level={LEVEL_ABOVE_THE_LEAF_UNITS} />,
		);

		const risky = await screen.findByText(/Risky Delivery/);
		const certain = screen.getByText(/Certain Delivery/);

		expect(risky.closest(".MuiChip-root")).toHaveStyle({
			backgroundColor: riskyColor,
		});
		expect(certain.closest(".MuiChip-root")).toHaveStyle({
			backgroundColor: certainColor,
		});
	});

	it("should display feature count using correct terminology", async () => {
		const mockDeliveries = [
			getMockDelivery({
				name: "Feature Release",
				features: [1, 2, 3, 4, 5],
				portfolioId: 1,
				getFeatureCount: () => 5, // Override to return 5
			}),
		];

		mockDeliveryService.getByUpperUnit.mockResolvedValue({
			active: mockDeliveries,
			archived: [],
		});

		renderWithProviders(
			<DeliveriesChips upperUnitId={1} level={LEVEL_ABOVE_THE_LEAF_UNITS} />,
		);

		await waitFor(() => {
			// Should use the "features" terminology from the terminology service
			expect(
				screen.getByText(/Feature Release.*5 Features/),
			).toBeInTheDocument();
		});
	});

	describe("never presents a portfolio delivery forecast as a certainty", () => {
		it("reads >95% on the portfolio chip for a delivery above 95% with work left", async () => {
			const mockDeliveries = [
				getMockDelivery({
					id: 1,
					name: "Q1 Release",
					likelihoodPercentage: 100,
					remainingWork: 25,
					portfolioId: 100,
				}),
			];

			mockDeliveryService.getByUpperUnit.mockResolvedValue({
				active: mockDeliveries,
				archived: [],
			});

			renderWithProviders(
				<DeliveriesChips
					upperUnitId={100}
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
				/>,
			);

			await waitFor(() => {
				expect(
					screen.getByText(/Q1 Release.*All Features: >95%/),
				).toBeInTheDocument();
			});
			expect(screen.queryByText(/All Features: 100%/)).not.toBeInTheDocument();
		});

		it("keeps the precise 95% for a delivery at the boundary", async () => {
			const mockDeliveries = [
				getMockDelivery({
					id: 1,
					name: "Q1 Release",
					likelihoodPercentage: 95,
					remainingWork: 25,
					portfolioId: 100,
				}),
			];

			mockDeliveryService.getByUpperUnit.mockResolvedValue({
				active: mockDeliveries,
				archived: [],
			});

			renderWithProviders(
				<DeliveriesChips
					upperUnitId={100}
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
				/>,
			);

			await waitFor(() => {
				expect(
					screen.getByText(/Q1 Release.*All Features: 95%/),
				).toBeInTheDocument();
			});
			expect(screen.queryByText(/All Features: >95%/)).not.toBeInTheDocument();
		});

		it("still reads 100% for a completed delivery with no work left", async () => {
			const mockDeliveries = [
				getMockDelivery({
					id: 1,
					name: "Q1 Release",
					likelihoodPercentage: 100,
					remainingWork: 0,
					portfolioId: 100,
				}),
			];

			mockDeliveryService.getByUpperUnit.mockResolvedValue({
				active: mockDeliveries,
				archived: [],
			});

			renderWithProviders(
				<DeliveriesChips
					upperUnitId={100}
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
				/>,
			);

			await waitFor(() => {
				expect(
					screen.getByText(/Q1 Release.*All Features: 100%/),
				).toBeInTheDocument();
			});
			expect(screen.queryByText(/All Features: >95%/)).not.toBeInTheDocument();
		});
	});

	describe("suppresses a portfolio delivery forecast built on too little throughput data", () => {
		it("shows a not-enough-data indicator instead of a percentage when the owning team lacks throughput history", async () => {
			const mockDeliveries = [
				getMockDelivery({
					id: 1,
					name: "New Team Release",
					likelihoodPercentage: 100,
					remainingWork: 25,
					hasSufficientData: false,
					portfolioId: 100,
				}),
			];

			mockDeliveryService.getByUpperUnit.mockResolvedValue({
				active: mockDeliveries,
				archived: [],
			});

			renderWithProviders(
				<DeliveriesChips
					upperUnitId={100}
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
				/>,
			);

			await waitFor(() => {
				expect(screen.getByText(/not enough.*data/i)).toBeInTheDocument();
			});
			expect(screen.queryByText(/All Features: 100%/)).not.toBeInTheDocument();
			expect(screen.queryByText(/All Features: >95%/)).not.toBeInTheDocument();
		});

		it("still shows the precise likelihood when the owning team has enough throughput data", async () => {
			const mockDeliveries = [
				getMockDelivery({
					id: 1,
					name: "Mature Team Release",
					likelihoodPercentage: 80,
					remainingWork: 25,
					hasSufficientData: true,
					portfolioId: 100,
				}),
			];

			mockDeliveryService.getByUpperUnit.mockResolvedValue({
				active: mockDeliveries,
				archived: [],
			});

			renderWithProviders(
				<DeliveriesChips
					upperUnitId={100}
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
				/>,
			);

			await waitFor(() => {
				expect(
					screen.getByText(/Mature Team Release.*All Features: 80%/),
				).toBeInTheDocument();
			});
			expect(screen.queryByText(/not enough.*data/i)).not.toBeInTheDocument();
		});

		it("does not suppress a completed delivery with no remaining work even when flagged insufficient", async () => {
			const mockDeliveries = [
				getMockDelivery({
					id: 1,
					name: "Done Release",
					likelihoodPercentage: 100,
					remainingWork: 0,
					hasSufficientData: false,
					portfolioId: 100,
				}),
			];

			mockDeliveryService.getByUpperUnit.mockResolvedValue({
				active: mockDeliveries,
				archived: [],
			});

			renderWithProviders(
				<DeliveriesChips
					upperUnitId={100}
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
				/>,
			);

			await waitFor(() => {
				expect(
					screen.getByText(/Done Release.*All Features: 100%/),
				).toBeInTheDocument();
			});
			expect(screen.queryByText(/not enough.*data/i)).not.toBeInTheDocument();
		});
	});

	it("should not fetch deliveries when portfolioId is 0 or undefined", () => {
		renderWithProviders(
			<DeliveriesChips upperUnitId={0} level={LEVEL_ABOVE_THE_LEAF_UNITS} />,
		);

		expect(mockDeliveryService.getByUpperUnit).not.toHaveBeenCalled();
	});

	it("should refetch deliveries when portfolioId changes", () => {
		const { rerender } = renderWithProviders(
			<DeliveriesChips upperUnitId={1} level={LEVEL_ABOVE_THE_LEAF_UNITS} />,
		);

		expect(mockDeliveryService.getByUpperUnit).toHaveBeenCalledWith(1);

		rerender(
			<DeliveriesChips upperUnitId={2} level={LEVEL_ABOVE_THE_LEAF_UNITS} />,
		);

		expect(mockDeliveryService.getByUpperUnit).toHaveBeenCalledWith(2);
		expect(mockDeliveryService.getByUpperUnit).toHaveBeenCalledTimes(2);
	});
});
