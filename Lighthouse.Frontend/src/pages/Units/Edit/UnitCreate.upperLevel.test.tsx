import { cleanup, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { Suspense } from "react";
import { MemoryRouter, Route, Routes } from "react-router";
import { afterEach, beforeAll, describe, expect, it, vi } from "vitest";
import type { IBoardInformation } from "../../../models/Boards/BoardInformation";
import type { ILevel } from "../../../models/Levels/Level";
import type { IConnectionMapping } from "../../../models/Mapping/ConnectionMapping";
import type { ITerminology } from "../../../models/Terminology";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	ApiServiceContext,
	type IApiServiceContext,
} from "../../../services/Api/ApiServiceContext";
import type { IConnectionMappingService } from "../../../services/Api/ConnectionMappingService";
import type { IUnitService } from "../../../services/Api/UnitService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
	createMockFeatureService,
	createMockLicensingService,
	createMockOptionalFeatureService,
	createMockPortfolioService,
	createMockSuggestionService,
	createMockTeamService,
	createMockTerminologyService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import { createMockProjectSettings } from "../../../tests/TestDataProvider";
import UnitDetail from "../Detail/UnitDetail";
import UnitCreate from "./UnitCreate";

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));
vi.mock("../../../hooks/useRbac", async (importOriginal) => ({
	...(await importOriginal<typeof import("../../../hooks/useRbac")>()),
	useRefreshPermissions: () => () => Promise.resolve(),
}));
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		status: "ready",
		canCreateTeam: true,
		canUpdateTeamData: true,
		canCreatePortfolio: true,
		canUpdatePortfolioData: true,
		maxTeamsWithoutPremium: 3,
		maxPortfoliosWithoutPremium: 1,
	}),
}));
vi.mock("../../../hooks/useUnitLists", () => ({
	useUnitListsChanged: () => () => Promise.resolve(),
	useTeamsLoader: () => () => Promise.resolve([]),
}));
vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original<
		typeof import("../../../services/UsageData/usageDataReporter")
	>()),
	useUsageDataReporter: () => vi.fn(),
}));

// ---------------------------------------------------------------------------------------------
// The organization: three levels, each with its own words, and one connection mapping a different type to each
// ---------------------------------------------------------------------------------------------

const NORTHWIND_JIRA = 1;

interface TheLevel {
	level: number;
	unit: string;
	type: string;
}

const SQUADS: TheLevel = { level: 1, unit: "Squad", type: "Story" };
const TRIBES: TheLevel = { level: 2, unit: "Tribe", type: "Epic" };
const DIVISIONS: TheLevel = { level: 3, unit: "Division", type: "Initiatives" };

const theLevels = [SQUADS, TRIBES, DIVISIONS];

const theLevelRows = (): ILevel[] =>
	theLevels.map(({ level, unit }) => ({
		level,
		ordinal: level,
		unitSingular: unit,
		unitPlural: `${unit}s`,
		itemSingular: "Work Item",
		itemPlural: "Work Items",
		unitCount: 1,
	}));

const theWords = (): ITerminology[] =>
	[
		["team", "Team", "Squad"],
		["teams", "Teams", "Squads"],
		["portfolio", "Portfolio", "Tribe"],
		["portfolios", "Portfolios", "Tribes"],
	].map(([key, defaultValue, value], index) => ({
		id: index + 1,
		key,
		defaultValue,
		description: key,
		value,
	}));

const theMapping = (): IConnectionMapping => ({
	connectionId: NORTHWIND_JIRA,
	usesItemTypes: true,
	version: "v-1",
	levels: theLevels.map(({ level, type }) => ({
		level,
		unitCount: 1,
		types: [{ name: type, onBothLevels: false }],
	})),
});

const aSavedDivision = () => ({
	...createMockProjectSettings(),
	id: 5,
	name: "Checkout Division",
	involvedTeams: [],
	workItemTypes: [DIVISIONS.type],
	workTrackingSystemConnectionId: NORTHWIND_JIRA,
	dataRetrievalValue: "project = NW",
	dataRetrievalSchema: {
		key: "jira.jql",
		displayLabel: "JQL Query",
		inputKind: "freetext" as const,
		isRequired: true,
		isWorkItemTypesRequired: true,
		wizardHint: null,
	},
});

const northwindJira = () =>
	new WorkTrackingSystemConnection({
		id: NORTHWIND_JIRA,
		name: "Northwind Jira",
		workTrackingSystem: "Jira",
		options: [],
		authenticationMethodKey: "jira.cloud",
	});

const aBoardHolding = (type: string, complete = false): IBoardInformation => ({
	dataRetrievalValue: "project = NW",
	workItemTypes: [type],
	toDoStates: complete ? ["Open"] : [],
	doingStates: complete ? ["In Progress"] : [],
	doneStates: complete ? ["Closed"] : [],
});

// ---------------------------------------------------------------------------------------------
// Steps
// ---------------------------------------------------------------------------------------------

interface TheApp {
	board: IBoardInformation;
	getMapping?: IConnectionMappingService["getMapping"];
}

const mountAt = (address: string, app: TheApp) => {
	const createUnit = vi.fn(async (_level: number, settings: object) => ({
		...settings,
		id: 8,
	}));
	const validateUnit = vi.fn().mockResolvedValue(true);
	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi.fn().mockResolvedValue(theWords());
	const suggestionService = createMockSuggestionService();
	suggestionService.getWorkItemTypesForTeams = vi.fn().mockResolvedValue([]);
	suggestionService.getWorkItemTypesForProjects = vi.fn().mockResolvedValue([]);
	suggestionService.getStatesForProjects = vi
		.fn()
		.mockResolvedValue({ toDoStates: [], doingStates: [], doneStates: [] });
	const licensingService = createMockLicensingService();
	licensingService.getLicenseStatus = vi.fn().mockResolvedValue({
		hasLicense: true,
		isValid: true,
		canUsePremiumFeatures: true,
	});
	const teamService = createMockTeamService();
	teamService.validateTeamSettings = vi.fn().mockResolvedValue(true);
	const portfolioService = createMockPortfolioService();

	const context: IApiServiceContext = createMockApiServiceContext({
		terminologyService,
		suggestionService,
		licensingService,
		updateSubscriptionService: createMockUpdateSubscriptionService(),
		featureService: createMockFeatureService(),
		optionalFeatureService: createMockOptionalFeatureService(),
		teamService,
		portfolioService,
		unitService: {
			createUnit,
			validateUnit,
			getUnit: vi.fn().mockResolvedValue({
				...aSavedDivision(),
				features: [],
				involvedTeams: [],
			}),
			getUnitSettings: vi.fn().mockResolvedValue(aSavedDivision()),
			refreshUnit: vi.fn().mockResolvedValue(undefined),
		} as unknown as IUnitService,
		workTrackingSystemService: {
			getConfiguredWorkTrackingSystems: vi
				.fn()
				.mockResolvedValue([northwindJira()]),
			getConnectionSummaries: vi.fn().mockResolvedValue([northwindJira()]),
		} as unknown as IApiServiceContext["workTrackingSystemService"],
		connectionsApi: {
			...createMockConnectionsApi([northwindJira() as never]),
			getConnectionChoices: vi.fn().mockResolvedValue([northwindJira()]),
			getBoards: vi.fn().mockResolvedValue([{ id: "7", name: "Northwind" }]),
			getBoard: vi.fn().mockResolvedValue(app.board),
		},
		levelService: { getLevels: vi.fn().mockResolvedValue(theLevelRows()) },
		connectionMappingService: {
			getMapping: app.getMapping ?? vi.fn().mockResolvedValue(theMapping()),
		},
	});

	renderWithQueryClient(
		<MemoryRouter initialEntries={[address]}>
			<ApiServiceContext.Provider value={context}>
				<TerminologyProvider>
					<Suspense fallback={null}>
						<Routes>
							<Route path="/levels/:level/units/new" element={<UnitCreate />} />
							<Route
								path="/levels/:level/units/:unit/:tab?"
								element={<UnitDetail />}
							/>
						</Routes>
					</Suspense>
				</TerminologyProvider>
			</ApiServiceContext.Provider>
		</MemoryRouter>,
	);

	return { createUnit, validateUnit };
};

const creatingAUnit = async (level: number, app: TheApp) => {
	const { createUnit, validateUnit } = mountAt(
		`/levels/${level}/units/new`,
		app,
	);
	const user = userEvent.setup();
	await user.click(
		await screen.findByRole("button", { name: "Northwind Jira" }),
	);
	await user.click(
		await screen.findByRole("button", { name: "Select Jira Board" }),
	);
	const dialog = await screen.findByRole("dialog");
	await user.click(await within(dialog).findByRole("combobox"));
	await user.click(await screen.findByRole("option", { name: "Northwind" }));
	const confirm = within(dialog).getByRole("button", { name: "Confirm" });
	await waitFor(() => expect(confirm).toBeEnabled());
	await user.click(confirm);
	return { user, createUnit, validateUnit };
};

/** Fills in one state per column, so only the types decide whether the Configure step may go on. */
const fillsInTheStates = async (user: ReturnType<typeof userEvent.setup>) => {
	const newState = (column: string) => screen.getByLabelText(`New ${column}`);
	await user.type(newState("To Do States"), "Open{Enter}");
	await user.type(newState("Doing States"), "In Progress{Enter}");
	await user.type(newState("Done States"), "Closed{Enter}");
};

// ---------------------------------------------------------------------------------------------
// Assertions
// ---------------------------------------------------------------------------------------------

const theTypesBox = async () => {
	const heading = await screen.findByText("Work Item Types");
	const box = heading.closest(".MuiCard-root");
	expect(box, "the types box is a card headed Work Item Types").not.toBeNull();
	return within(box as HTMLElement);
};

const expectBoxOffersOnly = async (level: TheLevel) => {
	const box = await theTypesBox();
	expect(
		await box.findByText(`From the ${level.unit} level on this connection`),
		`WHAT: the box does not say its types come from the ${level.unit} level. WHY: a form on level ${level.level} reads that level's mapping. HOW: name the unit term of the form's own level.`,
	).toBeVisible();
	const offered = box
		.getAllByRole("checkbox")
		.map((each) => each.closest("label")?.textContent);
	expect(
		offered,
		`WHAT: the box offers ${offered.join(", ")}. WHY: a form on level ${level.level} offers exactly the types the connection maps on that level. HOW: read the types of the form's own level, never another level's.`,
	).toEqual([level.type]);
	expect(box.queryByText("Pick at least one type.")).toBeNull();
	expect(
		screen.queryByText(new RegExp(`${level.type} is not mapped`)),
		`WHAT: ${level.type} is reported unmapped. WHY: the connection maps it on level ${level.level}. HOW: partition the board's types against the form's own level.`,
	).toBeNull();
};

// The pages load on first use, which costs seconds once; paying it here keeps it out of the first scenario.
const warmUp = async (
	address: string,
	type: string,
	shows: () => Promise<unknown>,
) => {
	mountAt(address, { board: aBoardHolding(type) });
	await shows();
	cleanup();
};

const theConnectionChoice = () =>
	screen.findByRole("button", { name: "Northwind Jira" }, { timeout: 30000 });

const theTypesBoxHeading = () =>
	screen.findByText("Work Item Types", {}, { timeout: 30000 });

beforeAll(async () => {
	await warmUp("/levels/1/units/new", SQUADS.type, theConnectionChoice);
	await warmUp("/levels/3/units/new", DIVISIONS.type, theConnectionChoice);
	await warmUp(
		"/levels/3/units/5/settings",
		DIVISIONS.type,
		theTypesBoxHeading,
	);
}, 90000);

afterEach(() => {
	vi.restoreAllMocks();
	globalThis.history.pushState({}, "", "/");
});

// ---------------------------------------------------------------------------------------------
// Scenarios
// ---------------------------------------------------------------------------------------------

describe("a form that creates a unit offers the types its connection maps to that unit's own level", () => {
	it.each(theLevels)(
		"on level $level, loading the board that holds $type offers $type from the $unit level",
		async (level) => {
			await creatingAUnit(level.level, { board: aBoardHolding(level.type) });

			await expectBoxOffersOnly(level);
		},
	);

	it("saves a level 3 unit with its level 3 type ticked from the board", async () => {
		const { user, createUnit, validateUnit } = await creatingAUnit(
			DIVISIONS.level,
			{
				board: aBoardHolding(DIVISIONS.type),
			},
		);
		await expectBoxOffersOnly(DIVISIONS);
		await fillsInTheStates(user);

		await user.click(await screen.findByRole("button", { name: "Next" }));
		await user.click(await screen.findByRole("button", { name: "Create" }));

		await waitFor(() =>
			expect(
				createUnit,
				"WHAT: no unit was created on level 3 with Initiatives ticked. WHY: the board's Initiatives are mapped on level 3. HOW: tick the board types the form's own level lists.",
			).toHaveBeenCalledWith(
				DIVISIONS.level,
				expect.objectContaining({ workItemTypes: [DIVISIONS.type] }),
			),
		);
		expect(
			validateUnit,
			"WHAT: the settings were not checked against level 3 before the save. WHY: only level 3 lists Initiatives, so a check against another level refuses them. HOW: check through the unit routes of the form's own level.",
		).toHaveBeenCalledWith(
			DIVISIONS.level,
			expect.objectContaining({ workItemTypes: [DIVISIONS.type] }),
		);
	});

	it("offers the level 3 types when a level 3 unit is made as a copy of another", async () => {
		globalThis.history.pushState({}, "", "/?cloneFrom=5");
		mountAt(`/levels/${DIVISIONS.level}/units/new`, {
			board: aBoardHolding(DIVISIONS.type),
		});

		await expectBoxOffersOnly(DIVISIONS);
	});

	it("offers the level 3 types in the settings of a level 3 unit", async () => {
		mountAt(`/levels/${DIVISIONS.level}/units/5/settings`, {
			board: aBoardHolding(DIVISIONS.type),
		});

		await expectBoxOffersOnly(DIVISIONS);
	});

	it("says the types could not be loaded on level 3, and offers no other level's types", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		await creatingAUnit(DIVISIONS.level, {
			board: aBoardHolding(DIVISIONS.type),
			getMapping: () => Promise.reject(new Error("the mapping is unreadable")),
		});

		const box = await theTypesBox();
		expect(
			await box.findByText("Could not load the types. Your selection is kept."),
		).toBeVisible();
		expect(
			box.queryAllByRole("checkbox"),
			"WHAT: the box offers types although the mapping could not be read. WHY: it would show an answer it does not have. HOW: show the could-not-load look instead.",
		).toEqual([]);
	});
});
