import { act, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { type ReactNode, useState } from "react";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { IBoardInformation } from "../../../models/Boards/BoardInformation";
import type { IConnectionMapping } from "../../../models/Mapping/ConnectionMapping";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	TEAM_LEVEL,
} from "../../../models/Mapping/UnitLevel";
import type { ITerminology } from "../../../models/Terminology";
import {
	type IWorkTrackingSystemConnection,
	WorkTrackingSystemConnection,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	ApiServiceContext,
	type IApiServiceContext,
} from "../../../services/Api/ApiServiceContext";
import type { IConnectionMappingService } from "../../../services/Api/ConnectionMappingService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
	createMockLicensingService,
	createMockOrganisationApi,
	createMockPortfolioService,
	createMockSuggestionService,
	createMockTeamService,
} from "../../../tests/MockApiServiceProvider";
import { pastTheAutosaveDelay } from "../../../tests/pastTheAutosaveDelay";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import {
	createMockProjectSettings,
	createMockTeamSettings,
} from "../../../tests/TestDataProvider";
import GeneralSettingsComponent from "../BaseSettings/GeneralSettingsComponent";
import CreateLeafUnitWizard from "../CreateWizards/CreateLeafUnitWizard";
import ModifyUpperUnitSettings from "../ProjectSettings/ModifyUpperUnitSettings";
import ModifyTeamSettings from "../Team/ModifyTeamSettings";
import WorkItemTypesComponent from "./WorkItemTypesComponent";

// Every person here is a System Admin, so a form that offered adding a type to anyone would offer it here.
vi.mock("../../../hooks/useRbac", () => ({
	useRbac: () => ({
		isLoading: false,
		isRbacEnabled: true,
		isSystemAdmin: true,
		canCreateTeam: true,
		canCreatePortfolio: true,
		isTeamAdmin: () => true,
		isPortfolioAdmin: () => true,
		summary: {
			isRbacEnabled: true,
			isSystemAdmin: true,
			canCreateTeam: true,
			canCreatePortfolio: true,
			adminTeamIds: [],
			adminPortfolioIds: [],
		},
	}),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		status: "ready",
		canCreateTeam: true,
		canUpdateTeamData: true,
		canCreatePortfolio: true,
		canUpdatePortfolioData: true,
		licenseStatus: null,
		maxTeamsWithoutPremium: 3,
		maxPortfoliosWithoutPremium: 1,
	}),
}));

// ---------------------------------------------------------------------------------------------
// The organization: its words, its connections and how each connection maps its types
// ---------------------------------------------------------------------------------------------

const NORTHWIND_JIRA = 1;
const SECOND_JIRA = 2;
const EMPTY_JIRA = 3;
const LINEAR = 4;

const FROM_THE_SQUAD_LEVEL = "From the Squad level on this connection";
const FROM_THE_INITIATIVE_LEVEL =
	"From the Initiative level on this connection";
const SUB_TASK_NOT_MAPPED =
	"Sub-task is not mapped on this connection. A System Admin can add it in Organization.";
const PICK_AT_LEAST_ONE = "Pick at least one type.";
const NOT_USED_BY_LINEAR = "Item types are not used by Linear";
const COULD_NOT_LOAD = "Could not load the types. Your selection is kept.";
const BUG_WAS_UNTICKED =
	"Bug is not mapped on this connection, so it was unticked. A System Admin can add it in Organization.";

const aMapping = (
	connectionId: number,
	teamTypes: string[],
	portfolioTypes: { name: string; onBothLevels: boolean }[] = [],
	usesItemTypes = true,
): IConnectionMapping => ({
	connectionId,
	usesItemTypes,
	version: `v-${connectionId}`,
	levels: [
		{
			level: 1,
			unitCount: 2,
			types: teamTypes.map((name) => ({ name, onBothLevels: false })),
		},
		{ level: 2, unitCount: 1, types: portfolioTypes },
	],
});

/** Northwind Jira maps Story, Bug and Task to the Team level, and Epic, also on the other level, to the Portfolio level. */
const theMappings: Record<number, IConnectionMapping> = {
	[NORTHWIND_JIRA]: aMapping(
		NORTHWIND_JIRA,
		["Story", "Bug", "Task"],
		[{ name: "Epic", onBothLevels: true }],
	),
	[SECOND_JIRA]: aMapping(SECOND_JIRA, ["story"]),
	[EMPTY_JIRA]: aMapping(EMPTY_JIRA, []),
	[LINEAR]: aMapping(LINEAR, [], [], false),
};

const theMappingOf = (connectionId: number) =>
	Promise.resolve(theMappings[connectionId]);

const aMappingThatNeverArrives = () =>
	new Promise<IConnectionMapping>(() => {});

const aMappingThatFails = () =>
	Promise.reject(new Error("the mapping could not be read"));

const aJiraConnection = (
	id: number,
	name: string,
	authenticationMethodKey = "jira.cloud",
) =>
	new WorkTrackingSystemConnection({
		id,
		name,
		workTrackingSystem: "Jira",
		options: [],
		authenticationMethodKey,
	});

const northwindJira = () => aJiraConnection(NORTHWIND_JIRA, "Northwind Jira");

const theLinearConnection = () =>
	new WorkTrackingSystemConnection({
		id: LINEAR,
		name: "Northwind Linear",
		workTrackingSystem: "Linear",
		options: [],
		authenticationMethodKey: "linear.apikey",
	});

const theWords = (): ITerminology[] =>
	[
		["team", "Team", "Squad"],
		["teams", "Teams", "Squads"],
		["portfolio", "Portfolio", "Initiative"],
		["portfolios", "Portfolios", "Initiatives"],
	].map(([key, defaultValue, value], index) => ({
		id: index + 1,
		key,
		defaultValue,
		description: key,
		value,
	}));

const squadsAndInitiatives = () => [
	{
		level: 1,
		ordinal: 1,
		unitSingular: "Squad",
		unitPlural: "Squads",
		itemSingular: "Work Item",
		itemPlural: "Work Items",
		unitCount: 2,
	},
	{
		level: 2,
		ordinal: 2,
		unitSingular: "Initiative",
		unitPlural: "Initiatives",
		itemSingular: "Feature",
		itemPlural: "Features",
		unitCount: 1,
	},
];

const aBoardAnswering = (workItemTypes: string[]): IBoardInformation => ({
	dataRetrievalValue: "project = NW",
	workItemTypes,
	toDoStates: [],
	doingStates: [],
	doneStates: [],
});

// ---------------------------------------------------------------------------------------------
// Steps
// ---------------------------------------------------------------------------------------------

interface TheApp {
	getMapping?: IConnectionMappingService["getMapping"];
	board?: IBoardInformation;
	/** The board's answers in turn, when Load from board runs more than once. */
	boards?: IBoardInformation[];
}

/** The services as the organization answers them; the mapping read answers as the scenario says. */
const theServices = ({
	getMapping = vi.fn(theMappingOf),
	board,
	boards = [],
}: TheApp) => {
	const getBoardInformation = vi
		.fn()
		.mockResolvedValue(board ?? aBoardAnswering([]));
	for (const answer of boards) {
		getBoardInformation.mockResolvedValueOnce(answer);
	}
	const terminologyService = createMockOrganisationApi();
	terminologyService.getTerminology = vi.fn().mockResolvedValue(theWords());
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
	teamService.getTeams = vi.fn().mockResolvedValue([]);
	teamService.getForecastFilterSchema = vi.fn().mockResolvedValue(null);
	const portfolioService = createMockPortfolioService();
	portfolioService.getPortfolios = vi.fn().mockResolvedValue([]);

	const context: IApiServiceContext = createMockApiServiceContext({
		organisationApi: terminologyService,
		suggestionService,
		licensingService,
		teamService,
		portfolioService,
		connectionsApi: {
			...createMockConnectionsApi(),
			getBoards: vi.fn().mockResolvedValue([{ id: "7", name: "Northwind" }]),
			getBoard: getBoardInformation,
		},
		levelService: {
			getLevels: vi.fn().mockResolvedValue(squadsAndInitiatives()),
		},
		connectionMappingService: { getMapping },
	});
	return { context, getMapping };
};

const renderInTheApp = (app: TheApp, ui: ReactNode) => {
	const services = theServices(app);
	renderWithQueryClient(
		<MemoryRouter>
			<ApiServiceContext.Provider value={services.context}>
				<TerminologyProvider>{ui}</TerminologyProvider>
			</ApiServiceContext.Provider>
		</MemoryRouter>,
	);
	return services;
};

/** A Squad's types on a connection, held the way a form holds them, so a tick or an untick shows. */
const ASquadsTypes = ({
	ticked,
	connectionId,
	onAdd,
	onRemove,
}: {
	ticked: string[];
	connectionId: number;
	onAdd: (type: string) => void;
	onRemove: (type: string) => void;
}) => {
	const [types, setTypes] = useState(ticked);
	return (
		<WorkItemTypesComponent
			workItemTypes={types}
			onAddWorkItemType={(type) => {
				onAdd(type);
				setTypes((current) => [...current, type]);
			}}
			onRemoveWorkItemType={(type) => {
				onRemove(type);
				setTypes((current) => current.filter((t) => t !== type));
			}}
			level={TEAM_LEVEL}
			connectionId={connectionId}
		/>
	);
};

const aSquadTicking = (
	ticked: string[],
	connectionId: number,
	getMapping?: IConnectionMappingService["getMapping"],
) => {
	const onAdd = vi.fn();
	const onRemove = vi.fn();
	renderInTheApp(
		{ getMapping },
		<ASquadsTypes
			ticked={ticked}
			connectionId={connectionId}
			onAdd={onAdd}
			onRemove={onRemove}
		/>,
	);
	return { onAdd, onRemove, user: userEvent.setup() };
};

const aSavedSquad = () => ({
	...createMockTeamSettings(),
	name: "Platform Squad",
	workItemTypes: ["Story", "Bug"],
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

const aSavedInitiative = () => ({
	...createMockProjectSettings(),
	name: "Checkout Initiative",
	workItemTypes: ["Epic"],
	workTrackingSystemConnectionId: NORTHWIND_JIRA,
	dataRetrievalValue: "type = Epic",
	dataRetrievalSchema: {
		key: "jira.jql",
		displayLabel: "JQL Query",
		inputKind: "freetext" as const,
		isRequired: true,
		isWorkItemTypesRequired: true,
		wizardHint: null,
	},
});

const aSquadOnLinear = () => ({
	...aSavedSquad(),
	workItemTypes: [],
	workTrackingSystemConnectionId: LINEAR,
	dataRetrievalValue: "NW",
	dataRetrievalSchema: {
		key: "linear.team",
		displayLabel: "Linear Team",
		inputKind: "freetext" as const,
		isRequired: true,
		isWorkItemTypesRequired: false,
		wizardHint: null,
	},
});

const theSquadSettingsOn = (
	connections: IWorkTrackingSystemConnection[],
	squad = aSavedSquad(),
	getMapping?: IConnectionMappingService["getMapping"],
) => {
	const saveTeamSettings = vi.fn().mockResolvedValue(undefined);
	const services = renderInTheApp(
		{ getMapping },
		<ModifyTeamSettings
			title="Squad settings"
			getWorkTrackingSystems={() => Promise.resolve(connections)}
			getTeamSettings={() => Promise.resolve(squad)}
			saveTeamSettings={saveTeamSettings}
			validateTeamSettings={() => Promise.resolve(true)}
		/>,
	);
	return { ...services, saveTeamSettings, user: userEvent.setup() };
};

/** The Squad settings of a Squad ticking Story and Bug on Northwind Jira, with another connection to move to. */
const theSquadSettingsWithAnotherConnection = async (
	others: IWorkTrackingSystemConnection[],
	getMapping?: IConnectionMappingService["getMapping"],
) => {
	const settings = theSquadSettingsOn(
		[northwindJira(), ...others],
		aSavedSquad(),
		getMapping,
	);
	await screen.findByRole("combobox", { name: "Select Work Tracking System" });
	return settings;
};

const changesTheConnectionTo = async (user: User, name: string) => {
	await user.click(
		screen.getByRole("combobox", { name: "Select Work Tracking System" }),
	);
	await user.click(await screen.findByRole("option", { name }));
};

const theInitiativeSettingsOn = (
	connections: IWorkTrackingSystemConnection[],
) =>
	renderInTheApp(
		{},
		<ModifyUpperUnitSettings
			level={LEVEL_ABOVE_THE_LEAF_UNITS}
			title="Initiative settings"
			getWorkTrackingSystems={() => Promise.resolve(connections)}
			getProjectSettings={() => Promise.resolve(aSavedInitiative())}
			getAllTeams={() => Promise.resolve([])}
			saveProjectSettings={vi.fn().mockResolvedValue(undefined)}
			validateProjectSettings={() => Promise.resolve(true)}
		/>,
	);

/** A System Admin starts creating a Squad, with every connection the scenario names to choose from. */
const creatingASquad = (
	connections: IWorkTrackingSystemConnection[],
	board?: IBoardInformation,
	boards?: IBoardInformation[],
) => {
	renderInTheApp(
		{ board, boards },
		<CreateLeafUnitWizard
			getConnections={vi.fn().mockResolvedValue(connections)}
			validateUnitSettings={vi.fn().mockResolvedValue(true)}
			saveUnitSettings={vi.fn().mockResolvedValue(undefined)}
			onCancel={vi.fn()}
		/>,
	);
	return userEvent.setup();
};

type User = ReturnType<typeof userEvent.setup>;

const choosesTheConnection = async (user: User, name: string) =>
	user.click(await screen.findByRole("button", { name }));

const loadsTheBoard = async (user: User) => {
	await user.click(
		await screen.findByRole("button", { name: "Select Jira Board" }),
	);
	const dialog = await screen.findByRole("dialog");
	await user.click(await within(dialog).findByRole("combobox"));
	await user.click(await screen.findByRole("option", { name: "Northwind" }));
	const confirm = within(dialog).getByRole("button", { name: "Confirm" });
	await waitFor(() => expect(confirm).toBeEnabled());
	await user.click(confirm);
};

/** Fills in the query and one state per column, so only the types decide whether the Configure step may go on. */
const fillsInEverythingButTheTypes = async (user: User) => {
	const query = await screen.findByLabelText("JQL Query");
	await user.clear(query);
	await user.type(query, "project = NW");
	await user.tab();
	const newState = (column: string) => screen.getByLabelText(`New ${column}`);
	await user.type(newState("To Do States"), "Open{Enter}");
	await user.type(newState("Doing States"), "In Progress{Enter}");
	await user.type(newState("Done States"), "Closed{Enter}");
};

const goesBackToChoosingTheConnection = async (user: User) => {
	await user.click(screen.getByRole("button", { name: "Back" }));
	await user.click(await screen.findByRole("button", { name: "Back" }));
};

/** A Squad's types on Northwind Jira ticked from its board, on the Configure step of the create wizard. */
const aSquadBeingCreatedWithStoryAndBugFromTheBoard = async (
	connections: IWorkTrackingSystemConnection[],
) => {
	const user = creatingASquad(connections, aBoardAnswering(["Story", "Bug"]));
	await choosesTheConnection(user, "Northwind Jira");
	await loadsTheBoard(user);
	await screen.findByRole("button", { name: "Next" });
	return user;
};

// ---------------------------------------------------------------------------------------------
// Assertions
// ---------------------------------------------------------------------------------------------

const theTypeCheckbox = (name: string) =>
	screen.queryByRole("checkbox", { name });

const theTypeCheckboxes = () => screen.queryAllByRole("checkbox");

const expectTicked = (name: string, ticked: boolean, why: string) => {
	const box = theTypeCheckbox(name);
	expect(
		box,
		`WHAT: no checkbox for ${name}. WHY: ${why}. HOW: offer each type the connection maps to the unit's level as a checkbox.`,
	).not.toBeNull();
	if (ticked) {
		expect(box, `WHAT: ${name} is not ticked. WHY: ${why}.`).toBeChecked();
	} else {
		expect(box, `WHAT: ${name} is ticked. WHY: ${why}.`).not.toBeChecked();
	}
};

const expectNoCheckboxFor = (name: string, why: string) =>
	expect(
		theTypeCheckbox(name),
		`WHAT: ${name} is offered as a checkbox. WHY: ${why}. HOW: offer only the types the connection maps to the unit's level.`,
	).toBeNull();

/** The types field: the card headed by the item word's Types, wherever on the form it sits. */
const theTypesField = () => {
	const field = screen.getByText("Work Item Types").closest(".MuiCard-root");
	expect(
		field,
		"the types field is a card headed Work Item Types",
	).not.toBeNull();
	return within(field as HTMLElement);
};

const expectNoWayToAddAType = () => {
	const field = theTypesField();
	expect(
		field.queryByRole("button", { name: /add/i }),
		"WHAT: the types field offers an add control. WHY: a unit only picks from what its connection maps; no one, System Admins included, adds a type there. HOW: remove the add control from the types field.",
	).toBeNull();
	expect(
		field.queryByRole("textbox"),
		"WHAT: the types field offers a field to type a type's name. WHY: a unit only picks from what its connection maps. HOW: offer checkboxes only.",
	).toBeNull();
	expect(
		field.queryByRole("combobox"),
		"WHAT: the types field offers a field to type or pick a free type name. WHY: a unit only picks from what its connection maps. HOW: offer checkboxes only.",
	).toBeNull();
};

const expectStoryKeptInTheLevelsSpellingAndBugDropped = () => {
	expectTicked(
		"story",
		true,
		"the new connection's level lists story, so the ticked Story is kept, spelled as the level spells it",
	);
	expectNoCheckboxFor(
		"Bug",
		"the new connection does not map Bug to the Squad level",
	);
};

afterEach(() => {
	vi.useRealTimers();
	vi.restoreAllMocks();
});

// ---------------------------------------------------------------------------------------------
// Scenarios
// ---------------------------------------------------------------------------------------------

describe("a Squad's settings offer the types its connection maps to the Squad level", () => {
	it("shows the Squad level's types as checkboxes with the Squad's own ticked, no way to add one, and no connection field when only one connection exists", async () => {
		const { getMapping } = theSquadSettingsOn([northwindJira()]);

		expect(await screen.findByText(FROM_THE_SQUAD_LEVEL)).toBeVisible();
		expectTicked("Story", true, "the Squad ticks Story");
		expectTicked("Bug", true, "the Squad ticks Bug");
		expectTicked(
			"Task",
			false,
			"Task is mapped but the Squad does not tick it",
		);
		expectNoWayToAddAType();
		expect(
			screen.queryByRole("combobox", { name: "Select Work Tracking System" }),
			"WHAT: the connection field shows with a single connection. WHY: with one connection there is nothing to choose. HOW: pick that connection and hide the field.",
		).toBeNull();
		expect(getMapping).toHaveBeenCalledWith(NORTHWIND_JIRA);
	});

	it("unticks a type and ticks it again", async () => {
		const { onAdd, onRemove, user } = aSquadTicking(
			["Story", "Bug"],
			NORTHWIND_JIRA,
		);
		const bug = await screen.findByRole("checkbox", { name: "Bug" });

		await user.click(bug);
		expectTicked("Bug", false, "the Squad unticked Bug");
		await user.click(bug);

		expectTicked(
			"Bug",
			true,
			"a mapped type the Squad unticked can be ticked again",
		);
		expectTicked("Story", true, "Story is left as it was");
		expect(onRemove).toHaveBeenCalledWith("Bug");
		expect(onAdd).toHaveBeenCalledWith("Bug");
	});

	it("asks for a pick when the connection maps nothing to the Squad level", async () => {
		aSquadTicking([], EMPTY_JIRA);

		expect(await screen.findByText(PICK_AT_LEAST_ONE)).toBeVisible();
		expect(theTypeCheckboxes()).toEqual([]);
		expectNoWayToAddAType();
	});

	it("says in the Squad settings that a Linear connection does not use item types, where the types would be", async () => {
		theSquadSettingsOn([theLinearConnection()], aSquadOnLinear());

		expect(await screen.findByText(NOT_USED_BY_LINEAR)).toBeVisible();
		expect(screen.queryByText(PICK_AT_LEAST_ONE)).toBeNull();
		expectNoWayToAddAType();
	});

	it("shows the Squad's own types as read-only chips beside a spinner while the mapping is on its way", async () => {
		aSquadTicking(["Story", "Bug"], NORTHWIND_JIRA, aMappingThatNeverArrives);

		expect(await screen.findByText("Story")).toBeVisible();
		expect(screen.getByText("Bug")).toBeVisible();
		expect(screen.getByRole("progressbar")).toBeVisible();
		expect(
			theTypeCheckboxes(),
			"WHAT: checkboxes show before the mapping arrived. WHY: nothing is known yet about what may be ticked. HOW: show the ticked types as read-only chips.",
		).toEqual([]);
		expect(
			screen.queryByTestId("CancelIcon"),
			"WHAT: a chip can be removed while loading. WHY: the chips are read-only until the mapping arrives.",
		).toBeNull();
		expectNoWayToAddAType();
	});

	it("keeps the Squad's selection and says so when the mapping cannot be loaded", async () => {
		const { onAdd, onRemove } = aSquadTicking(
			["Story", "Bug"],
			NORTHWIND_JIRA,
			aMappingThatFails,
		);

		expect(await screen.findByText(COULD_NOT_LOAD)).toBeVisible();
		expect(screen.getByText("Story")).toBeVisible();
		expect(screen.getByText("Bug")).toBeVisible();
		expect(screen.queryByRole("progressbar")).toBeNull();
		expect(
			onRemove,
			"WHAT: a failed load changed the selection. WHY: the stored selection must stay as it is. HOW: leave the ticked types untouched on failure.",
		).not.toHaveBeenCalled();
		expect(onAdd).not.toHaveBeenCalled();
	});
});

describe("an Initiative's settings offer the types its connection maps to the Initiative level", () => {
	it("warns on a type the connection also maps to the other level", async () => {
		theInitiativeSettingsOn([northwindJira()]);

		expect(await screen.findByText(FROM_THE_INITIATIVE_LEVEL)).toBeVisible();
		expectTicked("Epic", true, "the Initiative ticks Epic");
		expect(
			screen.queryByLabelText("Epic is on two levels"),
			"WHAT: Epic carries no warning named 'Epic is on two levels'. WHY: the connection maps Epic to both levels, which is allowed but warned about, and a screen reader must hear why. HOW: give the warning icon on a type on both levels that accessible name.",
		).not.toBeNull();
		expectNoCheckboxFor(
			"Story",
			"Story is mapped to the Squad level, not the Initiative level",
		);
	});
});

describe("the settings of a unit on a higher level that is not read", () => {
	it("say where the types come from without naming the level", async () => {
		const getMapping = vi.fn((connectionId: number) =>
			Promise.resolve({
				connectionId,
				usesItemTypes: true,
				version: "v1",
				levels: [
					{
						level: 3,
						unitCount: 0,
						types: [{ name: "Theme", onBothLevels: false }],
					},
				],
			}),
		);
		renderInTheApp(
			{ getMapping },
			<WorkItemTypesComponent
				workItemTypes={[]}
				onAddWorkItemType={vi.fn()}
				onRemoveWorkItemType={vi.fn()}
				level={3}
				connectionId={1}
			/>,
		);

		expect(
			await screen.findByText("From this level on this connection"),
		).toBeInTheDocument();
	});
});

describe("Load from board ticks only the types the connection maps", () => {
	it.each([
		{
			whose: "a Squad's",
			level: TEAM_LEVEL,
			settings: aSavedSquad(),
			mapped: "Story",
		},
		{
			whose: "an Initiative's",
			level: LEVEL_ABOVE_THE_LEAF_UNITS,
			settings: aSavedInitiative(),
			mapped: "Epic",
		},
	])(
		"in $whose settings, leaves only the mapped board type ticked and names the one that is not mapped",
		async ({ level, settings, mapped }) => {
			const onSettingsChange = vi.fn();
			renderInTheApp(
				{ board: aBoardAnswering([mapped, "Sub-task"]) },
				<GeneralSettingsComponent
					settings={settings}
					onSettingsChange={onSettingsChange}
					workTrackingSystems={[
						northwindJira(),
						aJiraConnection(SECOND_JIRA, "Second Jira"),
					]}
					selectedWorkTrackingSystem={northwindJira()}
					showWorkTrackingSystemSelection={true}
					level={level}
				/>,
			);
			const user = userEvent.setup();

			await loadsTheBoard(user);

			expect(await screen.findByText(SUB_TASK_NOT_MAPPED)).toBeVisible();
			const typesSet = onSettingsChange.mock.calls
				.filter(([key]) => key === "workItemTypes")
				.map(([, types]) => types as string[]);
			expect(
				typesSet.at(-1),
				"WHAT: the ticks after Load from board are not the mapped board type alone. WHY: Load from board replaces the ticks with the board types the level lists, so a type that is not on the board is unticked and Sub-task (not mapped) is never ticked. HOW: tick exactly the mapped board types.",
			).toEqual([mapped]);
			expect(typesSet.flat()).not.toContain("Sub-task");
		},
	);

	it("in the create wizard, unticks a type the board does not list, ticks the mapped board type and names the one that is not mapped", async () => {
		const user = creatingASquad(
			[northwindJira(), aJiraConnection(SECOND_JIRA, "Second Jira")],
			undefined,
			[
				aBoardAnswering(["Story", "Bug"]),
				aBoardAnswering(["Story", "Sub-task"]),
			],
		);
		await choosesTheConnection(user, "Northwind Jira");
		await loadsTheBoard(user);
		await user.click(await screen.findByRole("button", { name: "Back" }));

		await loadsTheBoard(user);

		expect(await screen.findByText(SUB_TASK_NOT_MAPPED)).toBeVisible();
		expectTicked("Story", true, "the board answers Story, which is mapped");
		expectTicked(
			"Bug",
			false,
			"Load from board replaces the ticks, and the board no longer lists Bug",
		);
		expectNoCheckboxFor(
			"Sub-task",
			"Sub-task is not mapped to the Squad level on this connection",
		);
	});
});

describe("changing a Squad's connection in the create wizard keeps what the new connection maps", () => {
	it("keeps Story in the level's spelling and says Bug was unticked when the new connection maps only story", async () => {
		const user = await aSquadBeingCreatedWithStoryAndBugFromTheBoard([
			northwindJira(),
			aJiraConnection(SECOND_JIRA, "Second Jira", "jira.scopedtoken"),
		]);
		await goesBackToChoosingTheConnection(user);

		await choosesTheConnection(user, "Second Jira");

		expect(await screen.findByText(BUG_WAS_UNTICKED)).toBeVisible();
		expect(screen.getByText(FROM_THE_SQUAD_LEVEL)).toBeVisible();
		expectStoryKeptInTheLevelsSpellingAndBugDropped();
	});

	it("goes on from Configure once the kept type and everything else is filled in", async () => {
		const user = await aSquadBeingCreatedWithStoryAndBugFromTheBoard([
			northwindJira(),
			aJiraConnection(SECOND_JIRA, "Second Jira", "jira.scopedtoken"),
		]);
		await goesBackToChoosingTheConnection(user);
		await choosesTheConnection(user, "Second Jira");

		await fillsInEverythingButTheTypes(user);

		await waitFor(() =>
			expect(
				screen.getByRole("button", { name: "Next" }),
				"WHAT: Next stays disabled with story kept and everything else filled in. WHY: the kept type is enough to go on. HOW: keep the mapped types across a connection change.",
			).toBeEnabled(),
		);
	});

	it("asks for a pick and will not go on, with everything else filled in, when the new connection maps nothing to the Squad level", async () => {
		const user = await aSquadBeingCreatedWithStoryAndBugFromTheBoard([
			northwindJira(),
			aJiraConnection(EMPTY_JIRA, "Empty Jira", "jira.scopedtoken"),
		]);
		await goesBackToChoosingTheConnection(user);

		await choosesTheConnection(user, "Empty Jira");
		await fillsInEverythingButTheTypes(user);

		expect(await screen.findByText(PICK_AT_LEAST_ONE)).toBeVisible();
		expect(
			screen.getByRole("button", { name: "Next" }),
			"WHAT: the wizard goes on with no type on a connector that uses types. WHY: a Squad with no type reads nothing. HOW: keep going on disabled until a type is picked.",
		).toBeDisabled();
	});
});

describe("changing a Squad's connection in its settings keeps what the new connection maps", () => {
	it("keeps Story in the level's spelling and says Bug was unticked when the new connection maps only story", async () => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		const { user, saveTeamSettings } =
			await theSquadSettingsWithAnotherConnection([
				aJiraConnection(SECOND_JIRA, "Second Jira"),
			]);

		await changesTheConnectionTo(user, "Second Jira");

		expect(await screen.findByText(BUG_WAS_UNTICKED)).toBeVisible();
		expectStoryKeptInTheLevelsSpellingAndBugDropped();
		await pastTheAutosaveDelay();
		expect(
			saveTeamSettings,
			"WHAT: the Squad was not saved with story alone after the change. WHY: a connection change that leaves a mapped type saves the kept types, spelled as the level spells them. HOW: write the kept types into the Squad's types and let autosave run.",
		).toHaveBeenCalledWith(
			expect.objectContaining({
				workTrackingSystemConnectionId: SECOND_JIRA,
				workItemTypes: ["story"],
			}),
		);
	});

	it("asks for a pick and saves nothing when the new connection maps nothing to the Squad level", async () => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		const { user, saveTeamSettings } =
			await theSquadSettingsWithAnotherConnection([
				aJiraConnection(EMPTY_JIRA, "Empty Jira"),
			]);

		await changesTheConnectionTo(user, "Empty Jira");

		expect(await screen.findByText(PICK_AT_LEAST_ONE)).toBeVisible();
		await pastTheAutosaveDelay();
		expect(
			saveTeamSettings,
			"WHAT: the Squad was saved with no type on a connector that uses types. WHY: a Squad with no type reads nothing. HOW: block the save until a type is picked.",
		).not.toHaveBeenCalled();
	});

	it("follows the connection chosen last when the mapping of the one chosen before answers late", async () => {
		let answerTheEmptyMapping: (mapping: IConnectionMapping) => void = () => {};
		const getMapping = vi.fn((connectionId: number) =>
			connectionId === EMPTY_JIRA
				? new Promise<IConnectionMapping>((resolve) => {
						answerTheEmptyMapping = resolve;
					})
				: theMappingOf(connectionId),
		);
		const { user } = await theSquadSettingsWithAnotherConnection(
			[
				aJiraConnection(EMPTY_JIRA, "Empty Jira"),
				aJiraConnection(SECOND_JIRA, "Second Jira"),
			],
			getMapping,
		);
		await changesTheConnectionTo(user, "Empty Jira");
		await changesTheConnectionTo(user, "Second Jira");
		await waitFor(() =>
			expect(
				screen.getByRole("combobox", { name: "Select Work Tracking System" }),
			).toHaveTextContent("Second Jira"),
		);

		await act(async () => {
			answerTheEmptyMapping(theMappings[EMPTY_JIRA]);
			await Promise.resolve();
		});

		expectStoryKeptInTheLevelsSpellingAndBugDropped();
		expect(
			screen.queryByText(PICK_AT_LEAST_ONE),
			"WHAT: the late answer for Empty Jira emptied the types of a Squad now on Second Jira. WHY: only the answer for the connection still chosen may change the ticks. HOW: apply a mapping answer only while its connection is selected.",
		).toBeNull();
		expect(screen.getByText(BUG_WAS_UNTICKED)).toBeVisible();
	});

	it("saves nothing while the new connection's mapping is on its way, and then saves the kept types", async () => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		let answerTheSecondMapping: (mapping: IConnectionMapping) => void =
			() => {};
		const getMapping = vi.fn((connectionId: number) =>
			connectionId === SECOND_JIRA
				? new Promise<IConnectionMapping>((resolve) => {
						answerTheSecondMapping = resolve;
					})
				: theMappingOf(connectionId),
		);
		const { user, saveTeamSettings } =
			await theSquadSettingsWithAnotherConnection(
				[aJiraConnection(SECOND_JIRA, "Second Jira")],
				getMapping,
			);
		await changesTheConnectionTo(user, "Second Jira");

		await pastTheAutosaveDelay();

		expect(
			saveTeamSettings,
			"WHAT: the Squad was saved while the new connection's mapping was still loading. WHY: that save carries the old ticks onto a connection that may not map them, and the server refuses it. HOW: hold the autosave until the new mapping has answered and the kept types are known.",
		).not.toHaveBeenCalled();
		await act(async () => {
			answerTheSecondMapping(theMappings[SECOND_JIRA]);
			await Promise.resolve();
		});
		await pastTheAutosaveDelay();
		expect(saveTeamSettings).toHaveBeenCalledWith(
			expect.objectContaining({
				workTrackingSystemConnectionId: SECOND_JIRA,
				workItemTypes: ["story"],
			}),
		);
	});
});
