import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { Delivery } from "../../../models/Delivery";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	type UpperUnitLevel,
} from "../../../models/Mapping/UnitLevel";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockDeliveryService,
	createMockFeatureService,
	createMockLevelService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import UpperUnitDeliveryView from "./UpperUnitDeliveryView";

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => {
			const terminologyMap: Record<string, string> = {
				delivery: "Delivery",
				deliveries: "Deliveries",
				feature: "Feature",
				features: "Features",
				workItems: "Work Items",
			};
			return terminologyMap[key] || key;
		},
	}),
}));

const buildPortfolio = (): Portfolio => {
	const portfolio = new Portfolio();
	portfolio.id = 1;
	portfolio.name = "Test Portfolio";
	portfolio.features = [];
	portfolio.involvedTeams = [];
	return portfolio;
};

const buildDelivery = (id: number, name: string): Delivery => {
	const delivery = new Delivery();
	delivery.id = id;
	delivery.name = name;
	delivery.date = new Date("2026-06-01").toISOString();
	delivery.features = [];
	delivery.likelihoodPercentage = 80;
	delivery.progress = 50;
	delivery.remainingWork = 5;
	delivery.totalWork = 10;
	delivery.featureLikelihoods = [];
	delivery.completionDates = [];
	return delivery;
};

const aLevel = (
	level: number,
	ordinal: number,
	itemSingular: string,
	itemPlural: string,
) => ({
	level,
	ordinal,
	unitSingular: "Unit",
	unitPlural: "Units",
	itemSingular,
	itemPlural,
});

const theThreeLevels = () => ({
	...createMockLevelService(),
	getLevels: vi
		.fn()
		.mockResolvedValue([
			aLevel(1, 1, "Task", "Tasks"),
			aLevel(2, 2, "Epic", "Epics"),
			aLevel(3, 3, "Change", "Changes"),
		]),
});

const renderView = (canEdit: boolean | undefined, deliveries: Delivery[]) => {
	const deliveryService = createMockDeliveryService();
	(
		deliveryService.getByUpperUnit as ReturnType<typeof vi.fn>
	).mockResolvedValue({ active: deliveries, archived: [] });

	const context = createMockApiServiceContext({
		deliveryService,
		featureService: createMockFeatureService(),
		levelService: theThreeLevels(),
	});

	const portfolio = buildPortfolio();

	const props =
		canEdit === undefined ? { unit: portfolio } : { unit: portfolio, canEdit };

	return renderWithQueryClient(
		<ApiServiceContext.Provider value={context}>
			<MemoryRouter>
				<SnackbarErrorHandler>
					<UpperUnitDeliveryView
						{...props}
						level={LEVEL_ABOVE_THE_LEAF_UNITS as UpperUnitLevel}
					/>
				</SnackbarErrorHandler>
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
};

describe("UpperUnitDeliveryView - RBAC action gating", () => {
	beforeEach(() => {
		vi.clearAllMocks();
	});

	it("shows Add Delivery, Edit, and Delete buttons when canEdit is true", async () => {
		const delivery = buildDelivery(7, "Phoenix Release");
		renderView(true, [delivery]);

		await waitFor(() => {
			expect(screen.getByText("Phoenix Release")).toBeInTheDocument();
		});

		expect(
			screen.getByRole("button", { name: "Add Delivery" }),
		).toBeInTheDocument();
		expect(screen.getByLabelText("edit")).toBeInTheDocument();
		expect(screen.getByLabelText("delete")).toBeInTheDocument();
	});

	it("hides Add Delivery, Edit, and Delete buttons when canEdit is false", async () => {
		const delivery = buildDelivery(7, "Phoenix Release");
		renderView(false, [delivery]);

		await waitFor(() => {
			expect(screen.getByText("Phoenix Release")).toBeInTheDocument();
		});

		expect(
			screen.queryByRole("button", { name: "Add Delivery" }),
		).not.toBeInTheDocument();
		expect(screen.queryByLabelText("edit")).not.toBeInTheDocument();
		expect(screen.queryByLabelText("delete")).not.toBeInTheDocument();
	});

	it("renders delivery list items when canEdit is false", async () => {
		const deliveries = [
			buildDelivery(7, "Phoenix Release"),
			buildDelivery(8, "Atlas Release"),
		];
		renderView(false, deliveries);

		await waitFor(() => {
			expect(screen.getByText("Phoenix Release")).toBeInTheDocument();
		});
		expect(screen.getByText("Atlas Release")).toBeInTheDocument();
	});
});

describe("UpperUnitDeliveryView on a unit above the Epics", () => {
	beforeEach(() => {
		vi.clearAllMocks();
	});

	it("says a Delivery holding a Change without Epics cannot be forecast and names that reason in the level's words", async () => {
		const delivery = buildDelivery(9, "Q4 release");
		delivery.likelihoodPercentage = 0;
		delivery.teamsWithoutForecast = [];
		delivery.outlookReasons = [
			{ kind: "ItemHasNoChildren", count: 1, names: [], level: 3 },
		];
		renderView(true, [delivery]);

		const chip = await screen.findByText("Cannot forecast");
		await userEvent.hover(chip);

		expect(await screen.findByRole("tooltip")).toHaveTextContent(
			"1 Change has no Epics.",
		);
	});
});
