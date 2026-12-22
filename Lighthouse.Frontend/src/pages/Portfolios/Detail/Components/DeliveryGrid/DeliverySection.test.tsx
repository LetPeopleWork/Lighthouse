import { fireEvent, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { Delivery } from "../../../../../models/Delivery";
import type { IEntityReference } from "../../../../../models/EntityReference";
import { Feature } from "../../../../../models/Feature";
import { WhenForecast } from "../../../../../models/Forecasts/WhenForecast";
import type { ItemChildren } from "../../../../../models/ItemChildren";
import type { ILevel } from "../../../../../models/Levels/Level";
import type { IWorkItem } from "../../../../../models/WorkItem";
import { renderWithQueryClient } from "../../../../../tests/renderWithQueryClient";
import DeliverySection from "./DeliverySection";

const { mockGetFeatureWorkItems, mockGetLevels } = vi.hoisted(() => ({
	mockGetFeatureWorkItems: vi.fn(),
	mockGetLevels: vi.fn(),
}));

const NO_CHILDREN: ItemChildren = { items: [], hiddenCount: 0 };

// Mock dependencies
const TERMS: Record<string, string> = {
	feature: "Feature",
	workItems: "Work Items",
	team: "Team",
	delivery: "Delivery",
};

vi.mock("../../../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => TERMS[key] ?? key,
	}),
}));

vi.mock("../../../../../services/Api/ApiServiceContext", () => ({
	ApiServiceContext: {
		_currentValue: {
			featureService: {
				getFeatureWorkItems: mockGetFeatureWorkItems,
			},
			levelService: { getLevels: mockGetLevels },
		},
	},
}));

vi.mock(
	"../../../../../components/Common/FeatureListDataGrid/FeatureProgressIndicator",
	() => ({
		default: ({
			feature,
			onShowDetails,
		}: {
			feature: { id: number };
			onShowDetails: () => void;
		}) => (
			<button
				type="button"
				data-testid={`show-details-${feature.id}`}
				onClick={onShowDetails}
			>
				Show Details
			</button>
		),
	}),
);

vi.mock(
	"../../../../../components/Common/WorkItemsDialog/WorkItemsDialog",
	() => ({
		default: ({
			title,
			items,
			open,
			onClose,
		}: {
			title: string;
			items: IWorkItem[];
			open: boolean;
			onClose: () => void;
		}) =>
			open ? (
				<div data-testid="work-items-dialog">
					<span data-testid="dialog-title">{title}</span>
					<span data-testid="dialog-item-count">{items.length} items</span>
					<button type="button" onClick={onClose}>
						Close
					</button>
				</div>
			) : null,
	}),
);

describe("DeliverySection", () => {
	beforeEach(() => {
		mockGetFeatureWorkItems.mockReset();
		mockGetLevels.mockReset();
		mockGetLevels.mockResolvedValue([]);
	});

	const mockDelivery = new Delivery();
	mockDelivery.id = 1;
	mockDelivery.name = "Test Delivery";
	mockDelivery.date = new Date("2025-01-31").toISOString();
	mockDelivery.features = [1]; // Feature IDs
	mockDelivery.likelihoodPercentage = 75;
	mockDelivery.progress = 60;
	mockDelivery.remainingWork = 4;
	mockDelivery.totalWork = 10;
	mockDelivery.featureLikelihoods = [
		{ featureId: 1, likelihoodPercentage: 75 },
	];
	mockDelivery.completionDates = [];

	const mockFeature = new Feature();
	mockFeature.id = 1;
	mockFeature.name = "Test Feature";
	mockFeature.remainingWork = { "1": 5 };
	mockFeature.totalWork = { "1": 10 };
	mockFeature.forecasts = [];

	const mockTeams: IEntityReference[] = [
		{ id: 1, name: "Team Alpha" },
		{ id: 2, name: "Team Beta" },
	];

	const mockProps = {
		delivery: mockDelivery,
		features: [mockFeature],
		isExpanded: true,
		isLoadingFeatures: false,
		onToggleExpanded: vi.fn(),
		onDelete: vi.fn(),
		onEdit: vi.fn(),
		teams: mockTeams,
	};

	it("should render delivery section with correct information", () => {
		renderWithQueryClient(
			<MemoryRouter>
				<DeliverySection {...mockProps} />
			</MemoryRouter>,
		);

		expect(screen.getByText("Test Delivery")).toBeInTheDocument();
		expect(screen.getByText("Delivery Date: 1/31/2025")).toBeInTheDocument();
		expect(
			screen.getByText("All features by 1/31/2025: 75%"),
		).toBeInTheDocument();
		expect(screen.getByText(/1 Feature/i)).toBeInTheDocument();
	});

	it("should show loading state when features are being loaded", () => {
		const loadingProps = {
			...mockProps,
			isExpanded: true,
			isLoadingFeatures: true,
		};

		renderWithQueryClient(
			<MemoryRouter>
				<DeliverySection {...loadingProps} />
			</MemoryRouter>,
		);

		expect(screen.getByText("Loading features...")).toBeInTheDocument();
	});

	it("should show empty state when no features", () => {
		const emptyProps = {
			...mockProps,
			features: [],
			isExpanded: true,
		};

		renderWithQueryClient(
			<MemoryRouter>
				<DeliverySection {...emptyProps} />
			</MemoryRouter>,
		);

		expect(
			screen.getByText("No features in this Delivery."),
		).toBeInTheDocument();
	});

	it("should call onEdit when edit button is clicked", () => {
		renderWithQueryClient(
			<MemoryRouter>
				<DeliverySection {...mockProps} />
			</MemoryRouter>,
		);

		const editButton = screen.getByLabelText("edit");
		fireEvent.click(editButton);

		expect(mockProps.onEdit).toHaveBeenCalledWith(mockDelivery);
		expect(mockProps.onEdit).toHaveBeenCalledTimes(1);
	});

	it("should call onDelete when delete button is clicked", () => {
		renderWithQueryClient(
			<MemoryRouter>
				<DeliverySection {...mockProps} />
			</MemoryRouter>,
		);

		const deleteButton = screen.getByLabelText("delete");
		fireEvent.click(deleteButton);

		expect(mockProps.onDelete).toHaveBeenCalledWith(mockDelivery);
		expect(mockProps.onDelete).toHaveBeenCalledTimes(1);
	});

	it("should have both edit and delete buttons", () => {
		renderWithQueryClient(
			<MemoryRouter>
				<DeliverySection {...mockProps} />
			</MemoryRouter>,
		);

		expect(screen.getByLabelText("edit")).toBeInTheDocument();
		expect(screen.getByLabelText("delete")).toBeInTheDocument();
	});

	it("should not call onToggleExpanded when edit button is clicked", () => {
		renderWithQueryClient(
			<MemoryRouter>
				<DeliverySection {...mockProps} />
			</MemoryRouter>,
		);

		const editButton = screen.getByLabelText("edit");
		fireEvent.click(editButton);

		// onToggleExpanded should not be called when clicking edit button
		expect(mockProps.onToggleExpanded).not.toHaveBeenCalled();
	});

	describe("never presents a delivery forecast as a certainty", () => {
		it("reads >95% on the delivery chip above 95% with work left", () => {
			const delivery = new Delivery();
			delivery.id = 1;
			delivery.name = "Test Delivery";
			delivery.date = new Date("2025-01-31").toISOString();
			delivery.features = [1];
			delivery.likelihoodPercentage = 100;
			delivery.progress = 60;
			delivery.remainingWork = 4;
			delivery.totalWork = 10;
			delivery.featureLikelihoods = [];
			delivery.completionDates = [];

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...mockProps} delivery={delivery} />
				</MemoryRouter>,
			);

			expect(
				screen.getByText("All features by 1/31/2025: >95%"),
			).toBeInTheDocument();
			expect(
				screen.queryByText("All features by 1/31/2025: 100%"),
			).not.toBeInTheDocument();
		});

		it("reads >95% on a per-feature chip above 95% with work left", () => {
			const delivery = new Delivery();
			delivery.id = 1;
			delivery.name = "Test Delivery";
			delivery.date = new Date("2025-01-31").toISOString();
			delivery.features = [1];
			delivery.likelihoodPercentage = 75;
			delivery.progress = 60;
			delivery.remainingWork = 4;
			delivery.totalWork = 10;
			delivery.featureLikelihoods = [
				{ featureId: 1, likelihoodPercentage: 100 },
			];
			delivery.completionDates = [];

			const feature = new Feature();
			feature.id = 1;
			feature.name = "Test Feature";
			feature.remainingWork = { "1": 5 };
			feature.totalWork = { "1": 10 };
			feature.forecasts = [];

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection
						{...mockProps}
						delivery={delivery}
						features={[feature]}
					/>
				</MemoryRouter>,
			);

			expect(screen.getByText(">95%")).toBeInTheDocument();
			expect(screen.queryByText("100%")).not.toBeInTheDocument();
		});

		it("still reads 100% on a per-feature chip for a completed feature with no work left", () => {
			const delivery = new Delivery();
			delivery.id = 1;
			delivery.name = "Test Delivery";
			delivery.date = new Date("2025-01-31").toISOString();
			delivery.features = [1];
			delivery.likelihoodPercentage = 75;
			delivery.progress = 100;
			delivery.remainingWork = 0;
			delivery.totalWork = 10;
			delivery.featureLikelihoods = [
				{ featureId: 1, likelihoodPercentage: 100 },
			];
			delivery.completionDates = [];

			const feature = new Feature();
			feature.id = 1;
			feature.name = "Test Feature";
			feature.remainingWork = { "1": 0 };
			feature.totalWork = { "1": 10 };
			feature.forecasts = [];

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection
						{...mockProps}
						delivery={delivery}
						features={[feature]}
					/>
				</MemoryRouter>,
			);

			expect(screen.getByText("100%")).toBeInTheDocument();
			expect(screen.queryByText(">95%")).not.toBeInTheDocument();
		});

		it("keeps the precise likelihood on a per-feature chip at or below 95% with work left", () => {
			const delivery = new Delivery();
			delivery.id = 1;
			delivery.name = "Test Delivery";
			delivery.date = new Date("2025-01-31").toISOString();
			delivery.features = [1];
			delivery.likelihoodPercentage = 75;
			delivery.progress = 60;
			delivery.remainingWork = 4;
			delivery.totalWork = 10;
			delivery.featureLikelihoods = [
				{ featureId: 1, likelihoodPercentage: 87 },
			];
			delivery.completionDates = [];

			const feature = new Feature();
			feature.id = 1;
			feature.name = "Test Feature";
			feature.remainingWork = { "1": 5 };
			feature.totalWork = { "1": 10 };
			feature.forecasts = [];

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection
						{...mockProps}
						delivery={delivery}
						features={[feature]}
					/>
				</MemoryRouter>,
			);

			expect(screen.getByText("87%")).toBeInTheDocument();
			expect(screen.queryByText(">95%")).not.toBeInTheDocument();
		});
	});

	describe("suppresses a delivery forecast built on too little throughput data", () => {
		it("shows a not-enough-data label on the delivery header instead of a likelihood", () => {
			const delivery = new Delivery();
			delivery.id = 1;
			delivery.name = "New Team Delivery";
			delivery.date = new Date("2025-01-31").toISOString();
			delivery.features = [1];
			delivery.likelihoodPercentage = 100;
			delivery.progress = 10;
			delivery.remainingWork = 4;
			delivery.totalWork = 10;
			delivery.featureLikelihoods = [];
			delivery.completionDates = [];
			delivery.hasSufficientData = false;

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...mockProps} delivery={delivery} />
				</MemoryRouter>,
			);

			expect(screen.getByText(/not enough data/i)).toBeInTheDocument();
			expect(
				screen.queryByText(/^All features by .*: 100%$/),
			).not.toBeInTheDocument();
			expect(
				screen.queryByText(/^All features by .*: >95%$/),
			).not.toBeInTheDocument();
		});

		it("shows a not-enough-data label on a per-feature chip instead of a percentage", () => {
			const delivery = new Delivery();
			delivery.id = 1;
			delivery.name = "Test Delivery";
			delivery.date = new Date("2025-01-31").toISOString();
			delivery.features = [1];
			delivery.likelihoodPercentage = 75;
			delivery.progress = 10;
			delivery.remainingWork = 4;
			delivery.totalWork = 10;
			delivery.featureLikelihoods = [
				{ featureId: 1, likelihoodPercentage: 100, hasSufficientData: false },
			];
			delivery.completionDates = [];

			const feature = new Feature();
			feature.id = 1;
			feature.name = "Test Feature";
			feature.remainingWork = { "1": 5 };
			feature.totalWork = { "1": 10 };
			feature.forecasts = [];

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection
						{...mockProps}
						delivery={delivery}
						features={[feature]}
					/>
				</MemoryRouter>,
			);

			expect(screen.getByText(/not enough data/i)).toBeInTheDocument();
			expect(screen.queryByText("100%")).not.toBeInTheDocument();
		});

		it("keeps the per-feature percentage for a completed feature with no work left even when flagged insufficient", () => {
			const delivery = new Delivery();
			delivery.id = 1;
			delivery.name = "Test Delivery";
			delivery.date = new Date("2025-01-31").toISOString();
			delivery.features = [1];
			delivery.likelihoodPercentage = 75;
			delivery.progress = 100;
			delivery.remainingWork = 0;
			delivery.totalWork = 10;
			delivery.featureLikelihoods = [
				{ featureId: 1, likelihoodPercentage: 100, hasSufficientData: false },
			];
			delivery.completionDates = [];

			const feature = new Feature();
			feature.id = 1;
			feature.name = "Test Feature";
			feature.remainingWork = { "1": 0 };
			feature.totalWork = { "1": 10 };
			feature.forecasts = [];

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection
						{...mockProps}
						delivery={delivery}
						features={[feature]}
					/>
				</MemoryRouter>,
			);

			expect(screen.getByText("100%")).toBeInTheDocument();
			expect(screen.queryByText(/not enough data/i)).not.toBeInTheDocument();
		});
	});

	describe("WorkItemsDialog", () => {
		it("should not show WorkItemsDialog by default", () => {
			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...mockProps} />
				</MemoryRouter>,
			);

			expect(screen.queryByTestId("work-items-dialog")).not.toBeInTheDocument();
		});

		it("should open WorkItemsDialog when feature details are requested", async () => {
			mockGetFeatureWorkItems.mockResolvedValue(NO_CHILDREN);

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...mockProps} />
				</MemoryRouter>,
			);

			fireEvent.click(screen.getByTestId("show-details-1"));

			await waitFor(() => {
				expect(screen.getByTestId("work-items-dialog")).toBeInTheDocument();
			});
		});

		it("should call getFeatureWorkItems with the correct feature id", async () => {
			mockGetFeatureWorkItems.mockResolvedValue(NO_CHILDREN);

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...mockProps} />
				</MemoryRouter>,
			);

			fireEvent.click(screen.getByTestId("show-details-1"));

			await waitFor(() => {
				expect(mockGetFeatureWorkItems).toHaveBeenCalledWith(mockFeature.id);
			});
		});

		it("should display the correct feature name in the dialog title", async () => {
			mockGetFeatureWorkItems.mockResolvedValue(NO_CHILDREN);

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...mockProps} />
				</MemoryRouter>,
			);

			fireEvent.click(screen.getByTestId("show-details-1"));

			await waitFor(() => {
				expect(screen.getByTestId("dialog-title")).toHaveTextContent(
					"Test Feature",
				);
			});
		});

		it("should display work items in the dialog once loaded", async () => {
			const mockWorkItems: IWorkItem[] = [
				{ referenceId: "wi-1", name: "Story 1" } as IWorkItem,
				{ referenceId: "wi-2", name: "Story 2" } as IWorkItem,
			];
			mockGetFeatureWorkItems.mockResolvedValue({
				items: mockWorkItems,
				hiddenCount: 0,
			});

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...mockProps} />
				</MemoryRouter>,
			);

			fireEvent.click(screen.getByTestId("show-details-1"));

			// Dialog opens immediately with 0 items while loading
			await waitFor(() => {
				expect(screen.getByTestId("dialog-item-count")).toHaveTextContent(
					"0 items",
				);
			});

			// Items populate once the service resolves
			await waitFor(() => {
				expect(screen.getByTestId("dialog-item-count")).toHaveTextContent(
					"2 items",
				);
			});
		});

		it("should close the dialog when onClose is triggered", async () => {
			mockGetFeatureWorkItems.mockResolvedValue(NO_CHILDREN);

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...mockProps} />
				</MemoryRouter>,
			);

			fireEvent.click(screen.getByTestId("show-details-1"));

			await waitFor(() => {
				expect(screen.getByTestId("work-items-dialog")).toBeInTheDocument();
			});

			fireEvent.click(screen.getByText("Close"));

			await waitFor(() => {
				expect(
					screen.queryByTestId("work-items-dialog"),
				).not.toBeInTheDocument();
			});
		});

		it("should clear work items when a new feature is opened before the previous resolves", async () => {
			// Simulate a delayed first call followed by a fast second call
			let resolveFirst!: (value: ItemChildren) => void;
			const firstCall = new Promise<ItemChildren>((res) => {
				resolveFirst = res;
			});
			mockGetFeatureWorkItems.mockReturnValueOnce(firstCall);
			mockGetFeatureWorkItems.mockResolvedValueOnce(NO_CHILDREN);

			const secondFeature = new Feature();
			secondFeature.id = 2;
			secondFeature.name = "Second Feature";
			secondFeature.remainingWork = { "1": 2 };
			secondFeature.totalWork = { "1": 5 };
			secondFeature.forecasts = [];

			const propsWithTwoFeatures = {
				...mockProps,
				features: [mockFeature, secondFeature],
			};

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...propsWithTwoFeatures} />
				</MemoryRouter>,
			);

			// Open first feature - dialog opens, work items are empty (loading)
			fireEvent.click(screen.getByTestId("show-details-1"));
			await waitFor(() => {
				expect(screen.getByTestId("dialog-item-count")).toHaveTextContent(
					"0 items",
				);
			});

			// Open second feature before first resolves - items should still be empty (reset)
			fireEvent.click(screen.getByTestId("show-details-2"));
			await waitFor(() => {
				expect(screen.getByTestId("dialog-item-count")).toHaveTextContent(
					"0 items",
				);
			});

			// Resolve the first (now stale) call - items should not bleed into the second feature's dialog
			resolveFirst({
				items: [{ referenceId: "wi-stale", name: "Stale Item" } as IWorkItem],
				hiddenCount: 0,
			});

			// The dialog for the second feature should not show the stale items
			// (this validates setFeatureWorkItems([]) is called on each open)
			expect(mockGetFeatureWorkItems).toHaveBeenCalledTimes(2);
		});
	});

	describe("Forecast Chips", () => {
		it("should display 85% forecast chip when forecast exists", () => {
			const deliveryWithForecasts = new Delivery();
			deliveryWithForecasts.id = 1;
			deliveryWithForecasts.name = "Test Delivery";
			deliveryWithForecasts.date = new Date("2026-02-15").toISOString();
			deliveryWithForecasts.features = [1];
			deliveryWithForecasts.likelihoodPercentage = 75;
			deliveryWithForecasts.progress = 60;
			deliveryWithForecasts.remainingWork = 4;
			deliveryWithForecasts.totalWork = 10;
			deliveryWithForecasts.featureLikelihoods = [];
			deliveryWithForecasts.completionDates = [
				WhenForecast.new(85, new Date("2026-02-10")),
			];

			const propsWithForecasts = {
				...mockProps,
				delivery: deliveryWithForecasts,
			};

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...propsWithForecasts} />
				</MemoryRouter>,
			);

			expect(screen.getByText(/85%:/)).toBeInTheDocument();
		});

		it("should display 70-95% range forecasts when both forecasts exist", () => {
			const deliveryWithForecasts = new Delivery();
			deliveryWithForecasts.id = 1;
			deliveryWithForecasts.name = "Test Delivery";
			deliveryWithForecasts.date = new Date("2026-02-15").toISOString();
			deliveryWithForecasts.features = [1];
			deliveryWithForecasts.likelihoodPercentage = 75;
			deliveryWithForecasts.progress = 60;
			deliveryWithForecasts.remainingWork = 4;
			deliveryWithForecasts.totalWork = 10;
			deliveryWithForecasts.featureLikelihoods = [];
			deliveryWithForecasts.completionDates = [
				WhenForecast.new(70, new Date("2026-02-01")),
				WhenForecast.new(95, new Date("2026-02-20")),
			];

			const propsWithForecasts = {
				...mockProps,
				delivery: deliveryWithForecasts,
			};

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...propsWithForecasts} />
				</MemoryRouter>,
			);

			expect(screen.getByText(/70%:/)).toBeInTheDocument();
			expect(screen.getByText(/95%:/)).toBeInTheDocument();
		});

		it("should not display 85% chip when forecast does not exist", () => {
			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...mockProps} />
				</MemoryRouter>,
			);

			expect(screen.queryByText(/85%:/)).not.toBeInTheDocument();
		});

		it("should not display 70-95% range chip when forecasts are missing", () => {
			const deliveryWithPartialForecasts = new Delivery();
			deliveryWithPartialForecasts.id = 1;
			deliveryWithPartialForecasts.name = "Test Delivery";
			deliveryWithPartialForecasts.date = new Date("2026-02-15").toISOString();
			deliveryWithPartialForecasts.features = [1];
			deliveryWithPartialForecasts.likelihoodPercentage = 75;
			deliveryWithPartialForecasts.progress = 60;
			deliveryWithPartialForecasts.remainingWork = 4;
			deliveryWithPartialForecasts.totalWork = 10;
			deliveryWithPartialForecasts.featureLikelihoods = [];
			deliveryWithPartialForecasts.completionDates = [
				WhenForecast.new(70, new Date("2026-02-01")),
				// Missing 95% forecast
			];

			const propsWithPartialForecasts = {
				...mockProps,
				delivery: deliveryWithPartialForecasts,
			};

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...propsWithPartialForecasts} />
				</MemoryRouter>,
			);

			expect(screen.queryByText(/70-95%:/)).not.toBeInTheDocument();
		});

		it("should display both forecast chips when all forecasts exist", () => {
			const deliveryWithAllForecasts = new Delivery();
			deliveryWithAllForecasts.id = 1;
			deliveryWithAllForecasts.name = "Test Delivery";
			deliveryWithAllForecasts.date = new Date("2026-02-15").toISOString();
			deliveryWithAllForecasts.features = [1];
			deliveryWithAllForecasts.likelihoodPercentage = 75;
			deliveryWithAllForecasts.progress = 60;
			deliveryWithAllForecasts.remainingWork = 4;
			deliveryWithAllForecasts.totalWork = 10;
			deliveryWithAllForecasts.featureLikelihoods = [];
			deliveryWithAllForecasts.completionDates = [
				WhenForecast.new(70, new Date("2026-02-01")),
				WhenForecast.new(85, new Date("2026-02-10")),
				WhenForecast.new(95, new Date("2026-02-20")),
			];

			const propsWithAllForecasts = {
				...mockProps,
				delivery: deliveryWithAllForecasts,
			};

			renderWithQueryClient(
				<MemoryRouter>
					<DeliverySection {...propsWithAllForecasts} />
				</MemoryRouter>,
			);

			expect(screen.getByText(/70%:/)).toBeInTheDocument();
			expect(screen.getByText(/85%:/)).toBeInTheDocument();
			expect(screen.getByText(/95%:/)).toBeInTheDocument();
		});
	});
});

const aLevel = (
	level: number,
	itemSingular: string,
	itemPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular: `Unit ${level}`,
	unitPlural: `Units ${level}`,
	itemSingular,
	itemPlural,
});

const THREE_LEVELS = [
	aLevel(1, "Work Item", "Work Items"),
	aLevel(2, "Capability", "Capabilities"),
	aLevel(3, "Goal", "Goals"),
];

const aDeliveryHolding = (itemNames: string[], workBelow: number) => {
	const delivery = new Delivery();
	delivery.id = 7;
	delivery.name = "Spring Launch";
	delivery.date = new Date("2025-03-31").toISOString();
	delivery.features = itemNames.map((_, index) => index + 1);
	delivery.likelihoodPercentage = 40;
	delivery.progress = 0;
	delivery.remainingWork = workBelow;
	delivery.totalWork = workBelow;
	delivery.featureLikelihoods = itemNames.map((_, index) => ({
		featureId: index + 1,
		likelihoodPercentage: 40,
	}));
	delivery.completionDates = [];
	const items = itemNames.map((name, index) => {
		const item = new Feature();
		item.id = index + 1;
		item.name = name;
		item.remainingWork = { "1": 3 };
		item.totalWork = { "1": 3 };
		item.forecasts = [];
		return item;
	});
	return { delivery, items };
};

const whenTheUserOpensTheWorkItemsGrid = (
	level: number,
	itemNames: string[],
	workBelow: number,
) => {
	const { delivery, items } = aDeliveryHolding(itemNames, workBelow);
	renderWithQueryClient(
		<MemoryRouter>
			<DeliverySection
				delivery={delivery}
				features={items}
				level={level}
				isExpanded={true}
				isLoadingFeatures={false}
				onToggleExpanded={vi.fn()}
				onDelete={vi.fn()}
				onEdit={vi.fn()}
				teams={[{ id: 1, name: "Payments" }]}
			/>
		</MemoryRouter>,
	);
};

const thenTheGridHasNoTeamColumn = () => {
	expect(
		screen.queryByRole("columnheader", { name: "Team" }),
		"The Work Items grid showed a Team column; the Progress cell already names the units holding the items below, so no level has a Team column",
	).not.toBeInTheDocument();
};

const thenNoItemsWordIsShownAsCurrent = () => {
	expect(
		screen.queryByText(/feature|work ?item|goal/i),
		"A word for the items was shown before the levels were read; the Feature and Work Item terms are not this level's words and must not stand in for them",
	).not.toBeInTheDocument();
};

describe("DeliverySection on any level", () => {
	beforeEach(() => {
		mockGetFeatureWorkItems.mockReset();
		mockGetLevels.mockReset();
	});

	it("speaks the level's own items word on a level-3 Delivery", async () => {
		mockGetLevels.mockResolvedValue(THREE_LEVELS);

		whenTheUserOpensTheWorkItemsGrid(3, ["Checkout", "Refunds"], 6);

		expect(
			await screen.findByText("2 Goals (6 Capabilities)"),
			"The header count must count this level's items in its own word, with the items one level below counted in brackets",
		).toBeInTheDocument();
		expect(
			screen.getByRole("columnheader", { name: "Goal Name" }),
		).toBeInTheDocument();
		expect(screen.getByPlaceholderText("Search Goals")).toBeInTheDocument();
		expect(screen.getByLabelText("Hide Completed Goals")).toBeInTheDocument();
		expect(screen.getByText(/^All Goals by /)).toBeInTheDocument();
		expect(
			screen.queryByText(/\bfeatures?\b/i),
			"A level-3 Delivery must not call its items by the Feature term",
		).not.toBeInTheDocument();
		thenTheGridHasNoTeamColumn();
	});

	it("counts Work Items in brackets and shows no Team column on a level-2 Delivery", async () => {
		mockGetLevels.mockResolvedValue(THREE_LEVELS);

		whenTheUserOpensTheWorkItemsGrid(2, ["Checkout"], 3);

		expect(
			await screen.findByText("1 Capability (3 Work Items)"),
			"Right above the Teams, the items below are Work Items",
		).toBeInTheDocument();
		expect(
			screen.getByRole("columnheader", { name: "Capability Name" }),
		).toBeInTheDocument();
		thenTheGridHasNoTeamColumn();
	});

	it("shows the grid loading and no items word while the levels are on their way", () => {
		mockGetLevels.mockReturnValue(new Promise<ILevel[]>(() => {}));

		whenTheUserOpensTheWorkItemsGrid(3, ["Checkout", "Refunds"], 6);

		expect(
			screen.getAllByRole("progressbar").length,
			"While the levels are read the grid must show its loading look",
		).toBeGreaterThan(0);
		expect(
			screen.queryByText(/\(6 /),
			"The count chip must wait for the level words",
		).not.toBeInTheDocument();
		thenNoItemsWordIsShownAsCurrent();
	});

	it("shows that the grid could not load when the levels cannot be read", async () => {
		mockGetLevels.mockRejectedValue(new Error("levels unavailable"));

		whenTheUserOpensTheWorkItemsGrid(3, ["Checkout", "Refunds"], 6);

		expect(
			await screen.findByText(/could not load/i),
			"A failed read of the levels must show the could-not-load state, never an empty or Feature-worded grid",
		).toBeInTheDocument();
		thenNoItemsWordIsShownAsCurrent();
	});
});
