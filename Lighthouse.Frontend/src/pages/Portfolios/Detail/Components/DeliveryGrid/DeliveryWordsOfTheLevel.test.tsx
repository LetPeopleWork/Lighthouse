import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { Delivery } from "../../../../../models/Delivery";
import type { IFeature } from "../../../../../models/Feature";
import { WhenForecast } from "../../../../../models/Forecasts/WhenForecast";
import type { ILevel } from "../../../../../models/Levels/Level";
import type { UpperUnitLevel } from "../../../../../models/Mapping/UnitLevel";
import type { ITerminology } from "../../../../../models/Terminology";
import { ApiServiceContext } from "../../../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockDeliveryService,
	createMockFeatureService,
	createMockLevelService,
	createMockTerminologyService,
} from "../../../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../../../tests/renderWithQueryClient";
import UpperUnitDeliveryView from "../../UpperUnitDeliveryView";
import {
	aFeature,
	anAnswerNotGivenYet,
	aPortfolioHolding,
	PREMIUM,
} from "./DeliveryDialogTestKit";
import { createFeature, datedInProject } from "./DeliverySourceTabFixture";
import { timelineViewStore } from "./timeline/timelineView";

vi.mock("../../../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({ licenseStatus: PREMIUM }),
}));

// The chart is a third party's; what is read here is the key to the Teams, which the screen draws itself.
vi.mock("./timeline/DeliveryGanttChart", () => ({
	default: () => <div data-testid="delivery-gantt" />,
}));

const aLevel = (
	level: number,
	unitSingular: string,
	unitPlural: string,
	itemSingular: string,
	itemPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular,
	itemPlural,
	unitCount: 1,
});

const THE_LEVELS = [
	aLevel(1, "Team", "Teams", "Work Item", "Work Items"),
	aLevel(2, "Programme", "Programmes", "Epic", "Epics"),
	aLevel(3, "Strategy", "Strategies", "Goal", "Goals"),
];

// The words of the two lowest levels are also the organisation's Terminology.
const THE_TERMINOLOGY: ITerminology[] = [
	["team", "Team"],
	["teams", "Teams"],
	["portfolio", "Programme"],
	["portfolios", "Programmes"],
	["feature", "Epic"],
	["features", "Epics"],
	["delivery", "Delivery"],
	["deliveries", "Deliveries"],
].map(([key, value], index) => ({
	id: index + 1,
	key,
	value,
	defaultValue: value,
	description: "",
}));

type LevelsAnswer = "read" | "loading" | "failed";

const RELEASE_SOURCE = { key: "jira-release", displayName: "Release" };

const aDelivery = (): Delivery => {
	const delivery = new Delivery();
	delivery.id = 7;
	delivery.name = "Autumn launch";
	delivery.date = "2026-10-30T00:00:00Z";
	delivery.features = [1];
	delivery.likelihoodPercentage = 80;
	delivery.progress = 50;
	delivery.remainingWork = 5;
	delivery.totalWork = 10;
	delivery.featureLikelihoods = [];
	delivery.completionDates = [];
	return delivery;
};

const onDay = (day: number) => [
	WhenForecast.new(70, new Date(2026, 9, day)),
	WhenForecast.new(95, new Date(2026, 9, day + 2)),
];

const workedOnBy = (teamId: number, day: number) => ({
	teamId,
	startPercentiles: onDay(day),
	completionPercentiles: onDay(day + 3),
});

/** Worked on by the one Team the unit lists and by one it does not. */
const anItemSharedWithAnOutsider = (): IFeature => ({
	...createFeature(1, "Coral Reef Restoration"),
	startForecast: { source: "Forecast", percentiles: onDay(10) },
	forecasts: onDay(20),
	teamForecasts: [workedOnBy(5, 12), workedOnBy(9, 14)],
	teamsWithoutForecast: [],
});

interface Visit {
	level: number;
	levels?: LevelsAnswer;
	/** Whether the server can list the items of the unit. */
	itemsLoad?: boolean;
}

const theLevelsAnswering = (answer: LevelsAnswer) => {
	const levelService = createMockLevelService();
	const answers: Record<LevelsAnswer, () => Promise<ILevel[]>> = {
		read: () => Promise.resolve(THE_LEVELS),
		loading: () => anAnswerNotGivenYet<ILevel[]>().promise,
		failed: () => Promise.reject(new Error("The levels could not be read")),
	};
	vi.mocked(levelService.getLevels).mockImplementation(answers[answer]);
	return levelService;
};

const visitTheDeliveriesOfAUnit = ({
	level,
	levels = "read",
	itemsLoad = true,
}: Visit) => {
	const unit = aPortfolioHolding(3, "Growth", [
		aFeature(1, "Coral Reef Restoration"),
	]);
	unit.involvedTeams = [{ id: 5, name: "Zenith" }];

	const deliveryService = createMockDeliveryService();
	vi.mocked(deliveryService.getByUpperUnit).mockResolvedValue({
		active: [aDelivery()],
		archived: [],
	});
	vi.mocked(deliveryService.getDeliverySources).mockResolvedValue([
		RELEASE_SOURCE,
	]);
	vi.mocked(deliveryService.getDeliverySourceOptions).mockResolvedValue([
		datedInProject,
	]);
	vi.mocked(deliveryService.previewDeliverySource).mockResolvedValue({
		name: datedInProject.name,
		date: new Date("2026-10-15T00:00:00Z"),
		features: [],
		emptyBecause: "TaggedWorkNotTrackedByThisPortfolio",
	});

	const featureService = createMockFeatureService();
	if (itemsLoad) {
		vi.mocked(featureService.getFeaturesByIds).mockResolvedValue([
			anItemSharedWithAnOutsider(),
		]);
	} else {
		vi.mocked(featureService.getFeaturesByIds).mockRejectedValue(
			new Error("The items could not be read"),
		);
	}

	const terminologyService = createMockTerminologyService();
	vi.mocked(terminologyService.getAllTerminology).mockResolvedValue(
		THE_TERMINOLOGY,
	);

	const context = createMockApiServiceContext({
		deliveryService,
		featureService,
		terminologyService,
		levelService: theLevelsAnswering(levels),
	});

	renderWithQueryClient(
		<ApiServiceContext.Provider value={context}>
			<TerminologyProvider>
				<MemoryRouter>
					<SnackbarErrorHandler>
						<UpperUnitDeliveryView
							unit={unit}
							level={level as UpperUnitLevel}
						/>
					</SnackbarErrorHandler>
				</MemoryRouter>
			</TerminologyProvider>
		</ApiServiceContext.Provider>,
	);
};

const openTheDeliveryDialog = async () => {
	await userEvent.click(
		await screen.findByRole("button", { name: /add delivery/i }),
	);
};

const pickTheRelease = async () => {
	await userEvent.click(
		await screen.findByRole("button", { name: RELEASE_SOURCE.displayName }),
	);
	await userEvent.click(
		await screen.findByRole("combobox", { name: RELEASE_SOURCE.displayName }),
	);
	await userEvent.click(
		await screen.findByRole("option", { name: "Release 44 (Project X)" }),
	);
};

const showTheTeamsOnTheTimeline = async () => {
	await userEvent.click(await screen.findByText("Autumn launch"));
	await userEvent.click(
		await screen.findByRole("tab", { name: "Timeline" }, { timeout: 500 }),
	);
	await userEvent.click(await screen.findByRole("button", { name: "Teams" }));
};

const theItemsNotice = async () =>
	(await screen.findByText(/^Couldn't load/)).textContent;

const theReleaseNotice = async () =>
	(await screen.findByTestId("delivery-source-preview-empty")).textContent;

const theOutsider = async () =>
	(await screen.findByText(/^A Team from outside/)).textContent;

const RETRY = "Close this dialog and open it again to retry.";

beforeEach(() => {
	localStorage.clear();
	// The timeline remembers what was last shown outside React, so it would outlive a test.
	timelineViewStore.forget();
});

describe.each([
	{ level: 3, unit: "Strategy", items: "Goals" },
	{ level: 2, unit: "Programme", items: "Epics" },
])("the Deliveries of a $unit", ({ level, unit, items }) => {
	it(`name the ${unit} and its ${items} when the items cannot be loaded`, async () => {
		visitTheDeliveriesOfAUnit({ level, itemsLoad: false });

		await openTheDeliveryDialog();

		expect(await theItemsNotice()).toBe(
			`Couldn't load this ${unit}'s ${items}. ${RETRY}`,
		);
	});

	it(`name them when the ${unit} tracks none of a Release's work`, async () => {
		visitTheDeliveriesOfAUnit({ level });

		await openTheDeliveryDialog();
		await pickTheRelease();

		expect(await theReleaseNotice()).toBe(
			`Work is tagged against this Release, but none of those ${items} are tracked by this ${unit}. Widen what the ${unit} covers to bring them in.`,
		);
	});

	it(`call a Team the ${unit} does not list an outsider to the ${unit}`, async () => {
		visitTheDeliveriesOfAUnit({ level });

		await showTheTeamsOnTheTimeline();

		expect(await theOutsider()).toBe(`A Team from outside this ${unit}`);
	});
});

describe("the Delivery dialog while the levels are not read", () => {
	it.each(["loading", "failed"] as const)(
		"leaves the word of a higher unit and of its items out while the levels are %s",
		async (levels) => {
			visitTheDeliveriesOfAUnit({ level: 3, levels, itemsLoad: false });

			await openTheDeliveryDialog();
			const itemsNotice = await theItemsNotice();
			await pickTheRelease();
			const releaseNotice = await theReleaseNotice();

			expect(itemsNotice).toBe(`Couldn't load the items. ${RETRY}`);
			expect(releaseNotice).toMatch(/^Work is tagged against this Release/);
			// No word of any level, and no gap where one was left out.
			expect(releaseNotice).not.toMatch(
				/Strategy|Goal|Programme|Epic|Portfolio|Feature| {2}| [.,']/,
			);
		},
	);

	it("shows the words of a unit right above the Teams at once", async () => {
		visitTheDeliveriesOfAUnit({
			level: 2,
			levels: "loading",
			itemsLoad: false,
		});

		await openTheDeliveryDialog();

		expect(await theItemsNotice()).toBe(
			`Couldn't load this Programme's Epics. ${RETRY}`,
		);
	});
});
