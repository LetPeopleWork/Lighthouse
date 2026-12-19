import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import { createElement, type ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Delivery } from "../../../../../models/Delivery";
import type { ArchivedDelivery } from "../../../../../models/Delivery/ArchivedDelivery";
import { Feature } from "../../../../../models/Feature";
import { Portfolio } from "../../../../../models/Portfolio/Portfolio";
import { DeliverySelectionMode } from "../../../../../models/WorkItemRules";
import { ApiError } from "../../../../../services/Api/ApiError";
import { makeArchivedDelivery } from "../../../../../tests/ArchivedDeliveryFixture";
import {
	createMockApiServiceContext,
	createMockDeliveryService,
	createMockFeatureService,
} from "../../../../../tests/MockApiServiceProvider";
import { useDeliveryManagement } from "./useDeliveryManagement";

const { terminology } = vi.hoisted(() => ({
	terminology: { current: {} as Record<string, string> },
}));

vi.mock("../../../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => terminology.current[key] ?? key,
	}),
}));

// The words a tenant who has renamed nothing sees, so most tests read like the shipped UI. Overriding
// one of them is the only way a noun hardcoded in a message shows up, because with the seeded words in
// place a literal and a lookup produce the same sentence.
const SEEDED_TERMS: Record<string, string> = {
	delivery: "Delivery",
	deliveries: "Deliveries",
	features: "Features",
};

// Mock the context
const mockDeliveryService = {
	getByUpperUnit: vi.fn(),
	create: vi.fn(),
	delete: vi.fn(),
	archive: vi.fn(),
	unarchive: vi.fn(),
};

const mockFeatureService = createMockFeatureService();
const mockGetFeaturesByIds = vi.fn();
mockFeatureService.getFeaturesByIds = mockGetFeaturesByIds;

const mockApiServiceContext = createMockApiServiceContext({
	deliveryService: {
		...createMockDeliveryService(),
		...mockDeliveryService,
	},
	featureService: mockFeatureService,
});

// Mock the error handler
const mockShowError = vi.fn();
vi.mock(
	"../../../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler",
	() => ({
		useErrorSnackbar: () => ({ showError: mockShowError }),
	}),
);

// Mock useContext
vi.mock("react", async () => {
	const actual = await vi.importActual("react");
	return {
		...actual,
		useContext: () => mockApiServiceContext,
	};
});

// A cache of its own per test, so no test reads an answer another one was given.
const withQueryClient = () => {
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	return ({ children }: { children: ReactNode }) =>
		createElement(QueryClientProvider, { client: queryClient }, children);
};

const portfolioDeliveries = (
	active: Delivery[] = [],
	archived: ArchivedDelivery[] = [],
) => ({ active, archived });

describe("useDeliveryManagement", () => {
	const getMockPortfolio = (overrides?: Partial<Portfolio>): Portfolio => {
		const portfolio = new Portfolio();
		portfolio.id = 1;
		portfolio.name = "Test Portfolio";
		portfolio.features = [];
		portfolio.involvedTeams = [];
		portfolio.tags = [];

		return Object.assign(portfolio, overrides);
	};

	const getMockDelivery = (overrides?: Partial<Delivery>): Delivery => {
		const delivery = new Delivery();
		delivery.id = 1;
		delivery.name = "Test Delivery";
		delivery.date = "2024-12-31";
		delivery.portfolioId = 1;
		delivery.features = [1, 2];
		delivery.likelihoodPercentage = 85;
		delivery.progress = 60;
		delivery.remainingWork = 20;
		delivery.totalWork = 50;
		delivery.featureLikelihoods = [];

		return Object.assign(delivery, overrides);
	};

	const getMockFeature = (overrides?: Partial<Feature>): Feature => {
		const feature = new Feature();
		feature.id = 1;
		feature.name = "Test Feature";
		feature.lastUpdated = new Date();
		feature.isUsingDefaultFeatureSize = false;
		feature.size = 5;
		feature.owningTeam = "Team A";
		feature.remainingWork = {};
		feature.totalWork = {};
		feature.projects = [];
		feature.forecasts = [];
		feature.state = "Active";
		feature.stateCategory = "Doing";
		feature.url = "http://example.com";

		return Object.assign(feature, overrides);
	};

	beforeEach(() => {
		vi.clearAllMocks();
		terminology.current = { ...SEEDED_TERMS };
	});

	describe("Initial State", () => {
		it("should initialize with correct default state", async () => {
			const portfolio = getMockPortfolio();
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			expect(result.current.deliveries).toEqual([]);
			// Read before the connection has been asked: the rows render against this, and anything
			// here that was not asked for would be named on screen as a source the portfolio follows.
			expect(result.current.deliverySources).toEqual([]);
			expect(result.current.isLoading).toBe(true);
			expect(result.current.showCreateModal).toBe(false);
			expect(result.current.selectedDelivery).toBeNull();
			expect(result.current.deleteDialogOpen).toBe(false);
			expect(result.current.deliveryToDelete).toBeNull();
			expect(result.current.expandedDeliveries).toEqual(new Set());
			expect(result.current.loadedFeatures).toEqual(new Map());
			expect(result.current.loadingFeaturesByDelivery).toEqual(new Set());

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});
		});

		it("should fetch deliveries on mount", async () => {
			const portfolio = getMockPortfolio();
			const deliveries = [
				getMockDelivery({ id: 1 }),
				getMockDelivery({ id: 2 }),
			];
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries(deliveries),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			expect(mockDeliveryService.getByUpperUnit).toHaveBeenCalledWith(
				portfolio.id,
			);
			expect(result.current.deliveries).toEqual(deliveries);
		});

		it("fetches the Deliveries of the other unit when the unit changes", async () => {
			const portfolio = getMockPortfolio();
			const otherUnit = Object.assign(getMockPortfolio(), {
				id: portfolio.id + 1,
			});
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);

			const { result, rerender } = renderHook(
				({ unit }) => useDeliveryManagement({ unit }),
				{ wrapper: withQueryClient(), initialProps: { unit: portfolio } },
			);
			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			rerender({ unit: otherUnit });

			await waitFor(() => {
				expect(mockDeliveryService.getByUpperUnit).toHaveBeenLastCalledWith(
					otherUnit.id,
				);
			});
		});

		it("should handle fetch deliveries error", async () => {
			const portfolio = getMockPortfolio();
			mockDeliveryService.getByUpperUnit.mockRejectedValue(
				new Error("Network error"),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			expect(mockShowError).toHaveBeenCalledWith("Failed to fetch Deliveries");
			expect(result.current.deliveries).toEqual([]);
		});
	});

	describe("Modal Management", () => {
		it("should open create modal when handleAddDelivery is called", async () => {
			const portfolio = getMockPortfolio();
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleAddDelivery();
			});

			expect(result.current.showCreateModal).toBe(true);
		});

		it("should close create modal when handleCloseCreateModal is called", async () => {
			const portfolio = getMockPortfolio();
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleAddDelivery();
			});
			expect(result.current.showCreateModal).toBe(true);

			act(() => {
				result.current.handleCloseCreateModal();
			});
			expect(result.current.showCreateModal).toBe(false);
		});

		it("should set selected delivery when handleEditDelivery is called", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery();
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleEditDelivery(delivery);
			});

			expect(result.current.selectedDelivery).toEqual(delivery);
		});

		it("should clear selected delivery when handleCloseEditModal is called", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery();
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleEditDelivery(delivery);
			});
			expect(result.current.selectedDelivery).toEqual(delivery);

			act(() => {
				result.current.handleCloseEditModal();
			});
			expect(result.current.selectedDelivery).toBeNull();
		});
	});

	describe("Delete Delivery", () => {
		it("should open delete dialog when handleDeleteDelivery is called", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery();
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleDeleteDelivery(delivery);
			});

			expect(result.current.deleteDialogOpen).toBe(true);
			expect(result.current.deliveryToDelete).toEqual(delivery);
		});

		it("should delete delivery when confirmation is accepted", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({ id: 1 });
			const remainingDeliveries = [getMockDelivery({ id: 2 })];

			mockDeliveryService.getByUpperUnit
				.mockResolvedValueOnce(
					portfolioDeliveries([delivery, ...remainingDeliveries]),
				)
				.mockResolvedValueOnce(portfolioDeliveries(remainingDeliveries));
			mockDeliveryService.delete.mockResolvedValue(null);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleDeleteDelivery(delivery);
			});
			expect(result.current.deliveryToDelete).toEqual(delivery);

			await act(async () => {
				await result.current.handleDeleteConfirmation(true);
			});

			expect(mockDeliveryService.delete).toHaveBeenCalledWith(delivery.id);
			expect(result.current.deleteDialogOpen).toBe(false);
			expect(result.current.deliveryToDelete).toBeNull();

			await waitFor(() => {
				expect(result.current.deliveries).toEqual(remainingDeliveries);
			});
		});

		it("should clean up expansion state when delivery is deleted", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({ id: 1 });
			const features = [getMockFeature({ id: 1 }), getMockFeature({ id: 2 })];

			mockDeliveryService.getByUpperUnit
				.mockResolvedValueOnce(portfolioDeliveries([delivery]))
				.mockResolvedValueOnce(portfolioDeliveries([]));
			mockDeliveryService.delete.mockResolvedValue(null);
			mockGetFeaturesByIds.mockResolvedValue(features);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			// Expand the delivery to load features
			act(() => {
				result.current.handleToggleExpanded(delivery.id);
			});

			await waitFor(() => {
				expect(result.current.expandedDeliveries.has(delivery.id)).toBe(true);
				expect(result.current.loadedFeatures.has(delivery.id)).toBe(true);
			});

			// Delete the delivery
			act(() => {
				result.current.handleDeleteDelivery(delivery);
			});

			await act(async () => {
				await result.current.handleDeleteConfirmation(true);
			});

			await waitFor(() => {
				expect(result.current.expandedDeliveries.has(delivery.id)).toBe(false);
				expect(result.current.loadedFeatures.has(delivery.id)).toBe(false);
			});
		});

		it("should not delete delivery when confirmation is rejected", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery();
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleDeleteDelivery(delivery);
			});

			await act(async () => {
				await result.current.handleDeleteConfirmation(false);
			});

			expect(mockDeliveryService.delete).not.toHaveBeenCalled();
			expect(result.current.deleteDialogOpen).toBe(false);
			expect(result.current.deliveryToDelete).toBeNull();
		});

		it("should handle delete delivery error", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery();
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);
			mockDeliveryService.delete.mockRejectedValue(new Error("Delete failed"));

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleDeleteDelivery(delivery);
			});

			await act(async () => {
				await result.current.handleDeleteConfirmation(true);
			});

			expect(mockShowError).toHaveBeenCalledWith("Failed to delete Delivery");
			expect(result.current.deleteDialogOpen).toBe(false);
			expect(result.current.deliveryToDelete).toBeNull();
		});
	});

	describe("Create Delivery", () => {
		it("should create delivery successfully", async () => {
			const portfolio = getMockPortfolio();
			const deliveryData = {
				name: "New Delivery",
				date: "2024-12-31",
				featureIds: [1, 2],
			};
			const newDelivery = getMockDelivery(deliveryData);

			mockDeliveryService.getByUpperUnit
				.mockResolvedValueOnce(portfolioDeliveries([]))
				.mockResolvedValueOnce(portfolioDeliveries([newDelivery]));
			mockDeliveryService.create.mockResolvedValue(null);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleAddDelivery();
			});
			expect(result.current.showCreateModal).toBe(true);

			await act(async () => {
				await result.current.handleCreateDelivery(deliveryData);
			});

			expect(mockDeliveryService.create).toHaveBeenCalledWith({
				upperUnitId: portfolio.id,
				name: deliveryData.name,
				date: new Date(deliveryData.date),
				featureIds: deliveryData.featureIds,
				selectionMode: undefined,
				rules: undefined,
				mode: undefined,
			});
			expect(result.current.showCreateModal).toBe(false);

			await waitFor(() => {
				expect(result.current.deliveries).toEqual([newDelivery]);
			});
		});

		it("should handle create delivery error", async () => {
			const portfolio = getMockPortfolio();
			const deliveryData = {
				name: "New Delivery",
				date: "2024-12-31",
				featureIds: [1, 2],
			};

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);
			mockDeliveryService.create.mockRejectedValue(new Error("Create failed"));

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			await act(async () => {
				await result.current.handleCreateDelivery(deliveryData);
			});

			expect(mockShowError).toHaveBeenCalledWith("Failed to create Delivery");
		});
	});

	describe("Delivery Update", () => {
		it("should update delivery and refresh list", async () => {
			const portfolio = getMockPortfolio();
			const deliveryData = {
				id: 1,
				name: "Updated Delivery",
				date: "2025-12-25",
				featureIds: [1, 2],
			};

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);
			const updateSpy = vi.fn().mockResolvedValue(undefined);
			mockApiServiceContext.deliveryService.update = updateSpy;
			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleEditDelivery(getMockDelivery({ id: 1 }));
			});

			expect(result.current.selectedDelivery).not.toBeNull();

			await act(async () => {
				await result.current.handleUpdateDelivery(deliveryData);
			});

			expect(updateSpy).toHaveBeenCalledWith({
				deliveryId: deliveryData.id,
				name: deliveryData.name,
				date: new Date("2025-12-25"),
				featureIds: [1, 2],
				selectionMode: undefined,
				rules: undefined,
				mode: undefined,
				concurrencyToken: undefined,
			});

			expect(result.current.selectedDelivery).toBeNull();
			expect(mockDeliveryService.getByUpperUnit).toHaveBeenCalledTimes(2); // Initial load + refresh
		});

		// Which entry of the work tracking system a delivery follows is two fields, and dropping
		// either one on the way to the server is indistinguishable from asking to follow nothing.
		it("carries which source entry the delivery follows through to the server", async () => {
			const portfolio = getMockPortfolio();

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);
			const updateSpy = vi.fn().mockResolvedValue(undefined);
			mockApiServiceContext.deliveryService.update = updateSpy;
			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			await act(async () => {
				await result.current.handleUpdateDelivery({
					id: 1,
					name: "Release 44",
					date: "2025-12-25",
					featureIds: [],
					selectionMode: DeliverySelectionMode.SourceBound,
					sourceKey: "jira-release",
					sourceReference: "10144",
				});
			});

			expect(updateSpy).toHaveBeenCalledWith({
				deliveryId: 1,
				name: "Release 44",
				date: new Date("2025-12-25"),
				featureIds: [],
				selectionMode: DeliverySelectionMode.SourceBound,
				sourceKey: "jira-release",
				sourceReference: "10144",
				rules: undefined,
				mode: undefined,
				concurrencyToken: undefined,
			});
		});

		it("carries the same pair through when the delivery is first created", async () => {
			const portfolio = getMockPortfolio();

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);
			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			await act(async () => {
				await result.current.handleCreateDelivery({
					name: "Release 44",
					date: "2025-12-25",
					featureIds: [],
					selectionMode: DeliverySelectionMode.SourceBound,
					sourceKey: "jira-release",
					sourceReference: "10144",
				});
			});

			expect(mockDeliveryService.create).toHaveBeenCalledWith({
				upperUnitId: portfolio.id,
				name: "Release 44",
				date: new Date("2025-12-25"),
				featureIds: [],
				selectionMode: DeliverySelectionMode.SourceBound,
				sourceKey: "jira-release",
				sourceReference: "10144",
				rules: undefined,
				mode: undefined,
			});
		});

		it("should handle update delivery error", async () => {
			const portfolio = getMockPortfolio();
			const deliveryData = {
				id: 1,
				name: "Updated Delivery",
				date: "2025-12-25",
				featureIds: [1],
			};

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);
			const updateSpy = vi.fn().mockRejectedValue(new Error("Update failed"));
			mockApiServiceContext.deliveryService.update = updateSpy;
			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleEditDelivery(getMockDelivery({ id: 1 }));
			});

			await act(async () => {
				await result.current.handleUpdateDelivery(deliveryData);
			});

			expect(mockShowError).toHaveBeenCalledWith("Failed to update Delivery");
			expect(result.current.selectedDelivery).not.toBeNull(); // Should remain open on error
		});

		it("says the Delivery is archived rather than telling the reader to refresh", async () => {
			const portfolio = getMockPortfolio();

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);
			// Both refusals arrive as a conflict; only the reason tells them apart.
			mockApiServiceContext.deliveryService.update = vi
				.fn()
				.mockRejectedValue(
					new ApiError(
						409,
						"Conflict",
						undefined,
						undefined,
						"delivery-archived",
					),
				);
			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleEditDelivery(getMockDelivery({ id: 1 }));
			});

			await act(async () => {
				await result.current.handleUpdateDelivery({
					id: 1,
					name: "Updated Delivery",
					date: "2025-12-25",
					featureIds: [1],
				});
			});

			expect(mockShowError).toHaveBeenCalledWith(
				"This Delivery is archived, so it can no longer be changed. Bring it back first.",
			);
		});

		it("should clear cached features when updating delivery and reload if expanded", async () => {
			const portfolio = getMockPortfolio();
			const deliveryData = {
				id: 1,
				name: "Updated Delivery",
				date: "2025-12-25",
				featureIds: [3, 4], // Different feature IDs to simulate changed features
			};

			const mockDelivery = getMockDelivery({ id: 1, features: [1, 2] });
			const updatedMockDelivery = getMockDelivery({ id: 1, features: [3, 4] });
			const mockFeatures = [
				getMockFeature({ id: 1 }),
				getMockFeature({ id: 2 }),
			];
			const updatedFeatures = [
				getMockFeature({ id: 3 }),
				getMockFeature({ id: 4 }),
			];

			// Track call counts
			let getByUpperUnitCallCount = 0;
			let getFeaturesByIdsCallCount = 0;

			// Setup delivery service
			mockDeliveryService.getByUpperUnit.mockImplementation(() => {
				getByUpperUnitCallCount++;
				// First call: initial load
				// Second call: fetchDeliveries() in handleUpdateDelivery
				// Third call: direct call in handleUpdateDelivery for feature reload
				if (getByUpperUnitCallCount <= 2) {
					return Promise.resolve(portfolioDeliveries([mockDelivery]));
				}
				return Promise.resolve(portfolioDeliveries([updatedMockDelivery]));
			});

			// Setup feature service to return different features based on IDs
			mockGetFeaturesByIds.mockImplementation((ids) => {
				getFeaturesByIdsCallCount++;
				if (JSON.stringify(ids) === JSON.stringify([1, 2])) {
					return Promise.resolve(mockFeatures);
				}
				if (JSON.stringify(ids) === JSON.stringify([3, 4])) {
					return Promise.resolve(updatedFeatures);
				}
				return Promise.resolve([]);
			});

			const updateSpy = vi.fn().mockResolvedValue(undefined);
			mockApiServiceContext.deliveryService.update = updateSpy;

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			// Expand delivery to load features into cache
			act(() => {
				result.current.handleToggleExpanded(1);
			});

			await waitFor(() => {
				expect(result.current.loadedFeatures.has(1)).toBe(true);
				expect(result.current.loadedFeatures.get(1)).toEqual(mockFeatures);
			});

			expect(getFeaturesByIdsCallCount).toBe(1);
			expect(getByUpperUnitCallCount).toBe(1);

			// Update the delivery
			act(() => {
				result.current.handleEditDelivery(mockDelivery);
			});

			await act(async () => {
				await result.current.handleUpdateDelivery(deliveryData);
			});

			// Verify update was called
			expect(updateSpy).toHaveBeenCalledWith({
				deliveryId: deliveryData.id,
				name: deliveryData.name,
				date: new Date("2025-12-25"),
				featureIds: [3, 4],
				selectionMode: undefined,
				rules: undefined,
				mode: undefined,
				concurrencyToken: undefined,
			});

			// Should have called getByUpperUnit twice more (fetchDeliveries + direct call)
			expect(getByUpperUnitCallCount).toBe(3);

			// Wait for features to be reloaded with updated feature IDs
			await waitFor(
				() => {
					expect(result.current.loadedFeatures.has(1)).toBe(true);
					const loadedFeatures = result.current.loadedFeatures.get(1);
					expect(loadedFeatures).toEqual(updatedFeatures);
				},
				{ timeout: 3000 },
			);

			// Should have called getFeaturesByIds twice (initial + reload)
			expect(getFeaturesByIdsCallCount).toBe(2);
		});

		// The edit itself went through. What failed is the re-read of the rows an expanded delivery is
		// showing, so the reader is left looking at the old ones with no sign of it unless we say so.
		it("says the rows on an expanded delivery could not be re-read after an edit", async () => {
			const expanded = getMockDelivery({ id: 1, features: [1, 2] });

			terminology.current = { ...SEEDED_TERMS, features: "Epics" };
			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([expanded]),
			);
			mockGetFeaturesByIds
				.mockResolvedValueOnce([getMockFeature({ id: 1 })])
				.mockRejectedValue(new Error("the connection is unreachable"));
			mockApiServiceContext.deliveryService.update = vi
				.fn()
				.mockResolvedValue(undefined);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: getMockPortfolio() }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleToggleExpanded(1);
			});

			await waitFor(() => {
				expect(result.current.loadedFeatures.has(1)).toBe(true);
			});

			await act(async () => {
				await result.current.handleUpdateDelivery({
					id: 1,
					name: "Renamed",
					date: "2025-12-25",
					featureIds: [1, 2],
				});
			});

			await waitFor(() => {
				expect(mockShowError).toHaveBeenCalledWith(
					"Failed to load Epics for Delivery",
				);
			});
			expect(result.current.loadingFeaturesByDelivery.has(1)).toBe(false);
		});
	});

	describe("Feature Expansion", () => {
		it("should toggle expansion state", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({ id: 1, features: [1, 2] });
			const features = [getMockFeature({ id: 1 }), getMockFeature({ id: 2 })];

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);
			mockGetFeaturesByIds.mockResolvedValue(features);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			// Initially not expanded
			expect(result.current.expandedDeliveries.has(delivery.id)).toBe(false);

			// Expand
			act(() => {
				result.current.handleToggleExpanded(delivery.id);
			});
			expect(result.current.expandedDeliveries.has(delivery.id)).toBe(true);

			// Collapse
			act(() => {
				result.current.handleToggleExpanded(delivery.id);
			});
			expect(result.current.expandedDeliveries.has(delivery.id)).toBe(false);
		});

		it("should load features when delivery is expanded", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({ id: 1, features: [1, 2] });
			const features = [getMockFeature({ id: 1 }), getMockFeature({ id: 2 })];

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);
			mockGetFeaturesByIds.mockResolvedValue(features);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleToggleExpanded(delivery.id);
			});

			expect(mockFeatureService.getFeaturesByIds).toHaveBeenCalledWith(
				delivery.features,
			);

			await waitFor(() => {
				expect(result.current.loadedFeatures.get(delivery.id)).toEqual(
					features,
				);
				expect(result.current.loadingFeaturesByDelivery.has(delivery.id)).toBe(
					false,
				);
			});
		});

		it("should not reload features if already loaded", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({ id: 1, features: [1, 2] });
			const features = [getMockFeature({ id: 1 }), getMockFeature({ id: 2 })];

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);
			mockGetFeaturesByIds.mockResolvedValue(features);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			// Expand first time
			act(() => {
				result.current.handleToggleExpanded(delivery.id);
			});

			await waitFor(() => {
				expect(result.current.loadedFeatures.get(delivery.id)).toEqual(
					features,
				);
			});

			// Collapse and expand again
			act(() => {
				result.current.handleToggleExpanded(delivery.id);
			});
			act(() => {
				result.current.handleToggleExpanded(delivery.id);
			});

			// Should only be called once
			expect(mockFeatureService.getFeaturesByIds).toHaveBeenCalledTimes(1);
		});

		it("should handle delivery with no features", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({ id: 1, features: [] });

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleToggleExpanded(delivery.id);
			});

			expect(mockFeatureService.getFeaturesByIds).not.toHaveBeenCalled();

			await waitFor(() => {
				expect(result.current.loadedFeatures.get(delivery.id)).toEqual([]);
			});
		});

		it("should handle feature loading error", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({ id: 1, features: [1, 2] });

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);
			mockGetFeaturesByIds.mockRejectedValue(new Error("Feature load failed"));

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleToggleExpanded(delivery.id);
			});

			await waitFor(() => {
				expect(mockShowError).toHaveBeenCalledWith(
					"Failed to load Features for Delivery",
				);
				expect(result.current.loadingFeaturesByDelivery.has(delivery.id)).toBe(
					false,
				);
			});
		});

		it("should track feature loading state", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({ id: 1, features: [1, 2] });
			let resolveFeatures: (value: Feature[]) => void;
			const featuresPromise = new Promise<Feature[]>((resolve) => {
				resolveFeatures = resolve;
			});

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);
			mockGetFeaturesByIds.mockReturnValue(featuresPromise);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleToggleExpanded(delivery.id);
			});

			// Should be loading
			expect(result.current.loadingFeaturesByDelivery.has(delivery.id)).toBe(
				true,
			);

			// Resolve the promise
			const features = [getMockFeature({ id: 1 }), getMockFeature({ id: 2 })];
			act(() => {
				resolveFeatures(features);
			});

			await waitFor(() => {
				expect(result.current.loadingFeaturesByDelivery.has(delivery.id)).toBe(
					false,
				);
				expect(result.current.loadedFeatures.get(delivery.id)).toEqual(
					features,
				);
			});
		});
	});

	describe("Archiving", () => {
		const archivedRow = (id: number, name: string): ArchivedDelivery =>
			makeArchivedDelivery({ id, name });

		it("keeps the retired Deliveries apart from the ones still running", async () => {
			const portfolio = getMockPortfolio();
			const live = getMockDelivery({ id: 1 });
			const retired = archivedRow(9, "Autumn Launch");

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([live], [retired]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			expect(result.current.deliveries).toEqual([live]);
			expect(result.current.archivedDeliveries).toEqual([retired]);
		});

		it("asks before archiving and does nothing while the question is open", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({
				id: 1,
				concurrencyToken: "11111111-1111-1111-1111-111111111111",
			});

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			await act(() => result.current.handleArchiveDelivery(delivery));

			expect(result.current.archiveDialogOpen).toBe(true);
			expect(result.current.deliveryToArchive).toEqual(delivery);
			expect(mockDeliveryService.archive).not.toHaveBeenCalled();
		});

		it("archives the version it is looking at, then reads the list again", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({
				id: 1,
				concurrencyToken: "11111111-1111-1111-1111-111111111111",
			});
			const retired = archivedRow(1, "Test Delivery");

			mockDeliveryService.getByUpperUnit
				.mockResolvedValueOnce(portfolioDeliveries([delivery]))
				.mockResolvedValueOnce(portfolioDeliveries([], [retired]));
			mockDeliveryService.archive.mockResolvedValue(undefined);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			await act(() => result.current.handleArchiveDelivery(delivery));

			await act(async () => {
				await result.current.handleArchiveConfirmation(true);
			});

			expect(mockDeliveryService.archive).toHaveBeenCalledWith(
				1,
				"11111111-1111-1111-1111-111111111111",
			);
			expect(result.current.archiveDialogOpen).toBe(false);
			expect(result.current.deliveryToArchive).toBeNull();

			await waitFor(() => {
				expect(result.current.deliveries).toEqual([]);
				expect(result.current.archivedDeliveries).toEqual([retired]);
			});
		});

		it("leaves the Delivery alone when the question is declined", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({ id: 1 });

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			await act(() => result.current.handleArchiveDelivery(delivery));

			await act(async () => {
				await result.current.handleArchiveConfirmation(false);
			});

			expect(mockDeliveryService.archive).not.toHaveBeenCalled();
			expect(result.current.archiveDialogOpen).toBe(false);
			expect(result.current.deliveries).toEqual([delivery]);
		});

		it("says a stale version was refused rather than reporting a plain failure", async () => {
			const portfolio = getMockPortfolio();
			const delivery = getMockDelivery({ id: 1 });

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([delivery]),
			);
			mockDeliveryService.archive.mockRejectedValue(
				new ApiError(409, "Request failed with status code 409"),
			);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			await act(() => result.current.handleArchiveDelivery(delivery));

			await act(async () => {
				await result.current.handleArchiveConfirmation(true);
			});

			expect(mockShowError).toHaveBeenCalledWith(
				expect.stringMatching(/changed by someone else/i),
			);
		});

		it("brings a retired Delivery back on the version it was last written at", async () => {
			const portfolio = getMockPortfolio();
			const retired = archivedRow(9, "Autumn Launch");

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([], [retired]),
			);
			mockDeliveryService.unarchive.mockResolvedValue(undefined);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			await act(async () => {
				await result.current.handleUnarchiveDelivery(retired);
			});

			expect(mockDeliveryService.unarchive).toHaveBeenCalledWith(
				9,
				"22222222-2222-2222-2222-222222222222",
			);
			expect(mockDeliveryService.getByUpperUnit).toHaveBeenCalledTimes(2);
		});
	});

	describe("Releasing a Delivery from its source", () => {
		it("keeps the name, date and features the source last set, and asks for Manual", async () => {
			const portfolio = getMockPortfolio();
			const bound = getMockDelivery({
				id: 5,
				name: "Aurora 3.1",
				date: "2026-09-12T00:00:00",
				features: [11, 12],
				concurrencyToken: "33333333-3333-3333-3333-333333333333",
			});

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);
			const updateSpy = vi.fn().mockResolvedValue(undefined);
			mockApiServiceContext.deliveryService.update = updateSpy;

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			await act(async () => {
				await result.current.handleUnbindDelivery(bound);
			});

			expect(updateSpy).toHaveBeenCalledWith({
				deliveryId: 5,
				name: "Aurora 3.1",
				date: new Date("2026-09-12T00:00:00"),
				featureIds: [11, 12],
				selectionMode: DeliverySelectionMode.Manual,
				concurrencyToken: "33333333-3333-3333-3333-333333333333",
			});
			expect(mockDeliveryService.getByUpperUnit).toHaveBeenCalledTimes(2);
		});

		// The dialog that asks for this promises the Delivery keeps the Features it has right now. An
		// expanded row that empties itself the moment the reader says yes breaks that promise in the
		// very words it was made, and nothing on this path ever fetches them back.
		it("leaves an expanded Delivery showing the same rows it was showing", async () => {
			const portfolio = getMockPortfolio();
			const bound = getMockDelivery({ id: 5, features: [11, 12] });
			const rowsOnScreen = [
				getMockFeature({ id: 11 }),
				getMockFeature({ id: 12 }),
			];

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([bound]),
			);
			mockGetFeaturesByIds.mockResolvedValue(rowsOnScreen);
			mockApiServiceContext.deliveryService.update = vi
				.fn()
				.mockResolvedValue(undefined);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			act(() => {
				result.current.handleToggleExpanded(5);
			});

			await waitFor(() => {
				expect(result.current.loadedFeatures.get(5)).toEqual(rowsOnScreen);
			});

			await act(async () => {
				await result.current.handleUnbindDelivery(bound);
			});

			expect(result.current.loadedFeatures.get(5)).toEqual(rowsOnScreen);
		});

		it("says so in the reader's own word for it when the server refuses", async () => {
			const portfolio = getMockPortfolio();

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);
			mockApiServiceContext.deliveryService.update = vi
				.fn()
				.mockRejectedValue(new Error("nope"));

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			await act(async () => {
				await result.current.handleUnbindDelivery(getMockDelivery({ id: 5 }));
			});

			expect(mockShowError).toHaveBeenCalledWith(
				"Failed to release this Delivery from its source",
			);
		});

		it("offers the sources this Portfolio's connection has, so a binding can be named", async () => {
			const portfolio = getMockPortfolio();

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);
			mockApiServiceContext.deliveryService.getDeliverySources = vi
				.fn()
				.mockResolvedValue([
					{ key: "jira-release", displayName: "Jira Release" },
				]);

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.deliverySources).toEqual([
					{ key: "jira-release", displayName: "Jira Release" },
				]);
			});
		});

		it("carries on with no sources at all when the connection cannot be asked", async () => {
			const portfolio = getMockPortfolio();

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([]),
			);
			mockApiServiceContext.deliveryService.getDeliverySources = vi
				.fn()
				.mockRejectedValue(new Error("offline"));

			const { result } = renderHook(
				() => useDeliveryManagement({ unit: portfolio }),
				{ wrapper: withQueryClient() },
			);

			await waitFor(() => {
				expect(result.current.isLoading).toBe(false);
			});

			expect(result.current.deliverySources).toEqual([]);
		});

		// A connection that has answered once and then stops must leave nothing of its answer behind:
		// the names it gave belonged to the portfolio that was on screen a moment ago, and showing them
		// against another one would tell the reader this portfolio follows something it does not. Rows
		// fall back to the raw stored key, which reads worse and is still true.
		it("forgets the names it was given when the connection stops answering, and carries on", async () => {
			const stillRunning = getMockDelivery({ id: 1, features: [1, 2] });

			mockDeliveryService.getByUpperUnit.mockResolvedValue(
				portfolioDeliveries([stillRunning]),
			);
			mockGetFeaturesByIds.mockResolvedValue([getMockFeature({ id: 1 })]);
			mockApiServiceContext.deliveryService.getDeliverySources = vi
				.fn()
				.mockResolvedValueOnce([
					{ key: "jira-release", displayName: "Jira Release" },
				])
				.mockRejectedValue(new Error("the connection is unreachable"));

			const { result, rerender } = renderHook(
				({ portfolio }: { portfolio: Portfolio }) =>
					useDeliveryManagement({ unit: portfolio }),
				{
					initialProps: { portfolio: getMockPortfolio({ id: 1 }) },
					wrapper: withQueryClient(),
				},
			);

			await waitFor(() => {
				expect(result.current.deliverySources).toEqual([
					{ key: "jira-release", displayName: "Jira Release" },
				]);
			});

			rerender({ portfolio: getMockPortfolio({ id: 2 }) });

			await waitFor(() => {
				expect(result.current.deliverySources).toEqual([]);
			});

			// Nobody is interrupted over it, and the page keeps doing everything else it does.
			expect(mockShowError).not.toHaveBeenCalled();
			expect(result.current.deliveries).toHaveLength(1);

			act(() => {
				result.current.handleToggleExpanded(1);
			});

			await waitFor(() => {
				expect(result.current.loadedFeatures.get(1)).toHaveLength(1);
			});
		});
	});
});
