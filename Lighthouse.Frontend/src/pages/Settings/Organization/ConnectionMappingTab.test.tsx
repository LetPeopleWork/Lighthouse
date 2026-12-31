import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import { Suspense } from "react";
import { MemoryRouter, Routes } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
// The area page is loaded lazily; importing it here loads it before any test runs, so no test pays for it.
import "../SettingsAreaPage";
import type { IConnectionMapping } from "../../../models/Mapping/ConnectionMapping";
import type { ITerminology } from "../../../models/Terminology";
import {
	type IWorkTrackingSystemConnection,
	WorkTrackingSystemConnection,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IConnectionMappingService } from "../../../services/Api/ConnectionMappingService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import { connectionsApiOver } from "../../../tests/connectionsApiOver";
import {
	createMockApiServiceContext,
	createMockBlackoutPeriodService,
	createMockConnectionMappingService,
	createMockLicensingService,
	createMockOptionalFeatureService,
	createMockRbacService,
	createMockRecurringBlackoutRuleService,
	createMockSettingsService,
	createMockTerminologyService,
	createMockWorkTrackingSystemService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import { settingsRoutes } from "../settingsRoutes";

// ---------------------------------------------------------------------------------------------
// The instance the System Admin looks at
// ---------------------------------------------------------------------------------------------

const JIRA = 1;
const LINEAR = 2;
const TEAM_A = 11;
const TEAM_B = 12;

const theConnections = (): IWorkTrackingSystemConnection[] => [
	new WorkTrackingSystemConnection({
		id: JIRA,
		name: "Jira Cloud",
		workTrackingSystem: "Jira",
		options: [
			{
				key: "url",
				value: "https://letpeoplework.atlassian.net/",
				isSecret: false,
				isOptional: false,
			},
		],
	}),
	new WorkTrackingSystemConnection({
		id: LINEAR,
		name: "Linear",
		workTrackingSystem: "Linear",
		options: [],
	}),
];

/** Story sits on both levels of the Jira connection; three Teams are on it. */
const theJiraMapping: IConnectionMapping = {
	connectionId: JIRA,
	usesItemTypes: true,
	version: "v-7",
	levels: [
		{
			level: 1,
			unitCount: 3,
			types: [
				{ name: "Story", onBothLevels: true },
				{ name: "Bug", onBothLevels: false },
				{ name: "Spike", onBothLevels: false },
			],
		},
		{
			level: 2,
			unitCount: 0,
			types: [
				{ name: "Epic", onBothLevels: false },
				{ name: "Story", onBothLevels: true },
			],
		},
	],
};

const theLinearMapping: IConnectionMapping = {
	connectionId: LINEAR,
	usesItemTypes: false,
	version: "v-1",
	levels: [
		{ level: 1, unitCount: 0, types: [] },
		{ level: 2, unitCount: 0, types: [] },
	],
};

const mappingOf = (connectionId: number) =>
	Promise.resolve(connectionId === JIRA ? theJiraMapping : theLinearMapping);

const aMappingThatNeverArrives = () =>
	new Promise<IConnectionMapping>(() => {});

const COULD_NOT_LOAD = "Could not load the mapping.";
const BOTH_LEVELS_LINE =
	"Story is on two levels. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker. Each Squad's and Initiative's query decides which Story items it reads.";

/** The organization calls its Teams Squads and its Portfolios Initiatives, in its levels and its terminology alike. */
const squadsAndInitiatives = () => [
	{
		level: 1,
		ordinal: 1,
		unitSingular: "Squad",
		unitPlural: "Squads",
		itemSingular: "Work Item",
		itemPlural: "Work Items",
		unitCount: 3,
	},
	{
		level: 2,
		ordinal: 2,
		unitSingular: "Initiative",
		unitPlural: "Initiatives",
		itemSingular: "Feature",
		itemPlural: "Features",
		unitCount: 0,
	},
];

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

// ---------------------------------------------------------------------------------------------
// Steps
// ---------------------------------------------------------------------------------------------

/** A person opens Organization, Connection mapping; the mapping service answers as the scenario says. */
const openConnectionMapping = (
	mappings: Partial<IConnectionMappingService>,
	{
		isSystemAdmin = true,
		path = "/settings/organization/connection-mapping",
		connections = theConnections(),
	} = {},
) => {
	const rbacService = createMockRbacService();
	rbacService.getAuthorizationSummary = vi.fn().mockResolvedValue({
		isRbacEnabled: true,
		isSystemAdmin,
		canCreateTeam: false,
		canCreatePortfolio: false,
	});
	const workTrackingSystemService = createMockWorkTrackingSystemService();
	workTrackingSystemService.getConfiguredWorkTrackingSystems = vi
		.fn()
		.mockResolvedValue(connections);
	const connectionMappingService = {
		...createMockConnectionMappingService(),
		...mappings,
	};
	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi.fn().mockResolvedValue(theWords());

	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				connectionsApi: connectionsApiOver(workTrackingSystemService),
				rbacService,
				workTrackingSystemService,
				connectionMappingService,
				terminologyService,
				levelService: {
					getLevels: vi.fn().mockResolvedValue(squadsAndInitiatives()),
				},
				licensingService: createMockLicensingService(),
				optionalFeatureService: createMockOptionalFeatureService(),
				settingsService: createMockSettingsService(),
				blackoutPeriodService: createMockBlackoutPeriodService(),
				recurringBlackoutRuleService: createMockRecurringBlackoutRuleService(),
			})}
		>
			<TerminologyProvider>
				<MemoryRouter initialEntries={[path]}>
					<Suspense fallback={null}>
						<Routes>{settingsRoutes()}</Routes>
					</Suspense>
				</MemoryRouter>
			</TerminologyProvider>
		</ApiServiceContext.Provider>,
	);

	return { connectionMappingService, rbacService };
};

const theChips = (name: string) =>
	screen
		.getAllByText(name, { exact: true })
		.map((label) => label.closest(".MuiChip-root"))
		.filter((chip): chip is HTMLElement => chip !== null);

const theAddTypeButtons = () =>
	screen.queryAllByRole("button", { name: "+ Add type" });

const theWholeMappingIsShown = async () =>
	expect(await screen.findByText("Spike")).toBeVisible();

afterEach(() => {
	vi.restoreAllMocks();
});

// ---------------------------------------------------------------------------------------------
// Scenarios
// ---------------------------------------------------------------------------------------------

describe("Organization, Connection mapping", () => {
	it("names each connection's sub-tab after the connection's name, as System, Connections does, even when it has an address", async () => {
		openConnectionMapping({ getMapping: vi.fn(mappingOf) });

		await theWholeMappingIsShown();
		expect(screen.getByRole("tab", { name: "Jira Cloud" })).toBeVisible();
		expect(screen.getByRole("tab", { name: "Linear" })).toBeVisible();
		expect(
			screen.queryByRole("tab", { name: "letpeoplework.atlassian.net" }),
			"a connection with an address is named by its name, not by the host of its address",
		).toBeNull();
	});

	it("shows a System Admin the tab after Structure & terms, a row of chips per level and the warning for a type on both levels", async () => {
		openConnectionMapping({ getMapping: vi.fn(mappingOf) });

		await theWholeMappingIsShown();
		expect(
			screen.queryByRole("heading", { name: "Defaults" }),
			"a level the server sends no defaults for has none to show",
		).toBeNull();
		const organizationTabs = screen
			.getAllByRole("tab")
			.map((tab) => tab.textContent);
		expect(
			organizationTabs.indexOf("Connection mapping"),
			"Connection mapping sits right after Structure & terms",
		).toBe(organizationTabs.indexOf("Structure & terms") + 1);
		expect(
			["Story", "Bug", "Spike", "Epic"].map((type) => theChips(type).length),
			"Story is a chip on both levels; Bug, Spike and Epic each on one",
		).toEqual([2, 1, 1, 1]);
		expect(
			theAddTypeButtons(),
			"each level row has its own + Add type",
		).toHaveLength(2);
		for (const storyChip of theChips("Story")) {
			expect(
				storyChip.querySelector('[data-testid^="Warning"]'),
				"a type on both levels carries the warning on each of its chips",
			).not.toBeNull();
		}
		expect(
			theChips("Bug")[0].querySelector('[data-testid^="Warning"]'),
		).toBeNull();
		expect(
			screen.getAllByText(BOTH_LEVELS_LINE),
			"one line under the rows per type on both levels",
		).toHaveLength(1);
	});

	it("adds a type after saying how many Squads could read it, sending the version it read", async () => {
		const addType = vi.fn().mockResolvedValue(undefined);
		openConnectionMapping({ getMapping: vi.fn(mappingOf), addType });
		await theWholeMappingIsShown();

		fireEvent.click(theAddTypeButtons()[0]);
		const dialog = await screen.findByRole("dialog");
		expect(
			within(dialog).getByText(
				"3 Squads on this connection could read it. None reads it until it is ticked.",
			),
		).toBeVisible();
		fireEvent.change(within(dialog).getByRole("textbox"), {
			target: { value: "Task" },
		});
		fireEvent.click(within(dialog).getByRole("button", { name: "Add" }));

		await waitFor(() =>
			expect(addType).toHaveBeenCalledWith(JIRA, 1, "Task", "v-7"),
		);
	});

	it("names the Teams that stop reading a removed type and removes it for exactly those Teams once confirmed", async () => {
		const getReaders = vi.fn().mockResolvedValue([
			{ level: 1, id: TEAM_A, name: "Team A" },
			{ level: 1, id: TEAM_B, name: "Team B" },
		]);
		const removeType = vi.fn().mockResolvedValue(undefined);
		openConnectionMapping({
			getMapping: vi.fn(mappingOf),
			getReaders,
			removeType,
		});
		await theWholeMappingIsShown();

		fireEvent.click(within(theChips("Spike")[0]).getByTestId("CancelIcon"));
		const declined = await screen.findByRole("dialog");
		fireEvent.click(within(declined).getByRole("button", { name: "Cancel" }));
		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
		expect(
			removeType,
			"a cancelled removal sends nothing",
		).not.toHaveBeenCalled();
		expect(
			theChips("Spike"),
			"a cancelled removal keeps the chip",
		).toHaveLength(1);

		fireEvent.click(within(theChips("Spike")[0]).getByTestId("CancelIcon"));
		const dialog = await screen.findByRole("dialog");
		expect(await within(dialog).findByText(/Team A/)).toBeVisible();
		expect(within(dialog).getByText(/Team B/)).toBeVisible();
		expect(
			within(dialog).getByText(
				"To move it to another level, Squads must tick it again there.",
			),
		).toBeVisible();
		expect(
			removeType,
			"nothing changes until the removal is confirmed",
		).not.toHaveBeenCalled();
		fireEvent.click(within(dialog).getByRole("button", { name: "Remove" }));

		await waitFor(() =>
			expect(removeType).toHaveBeenCalledWith(JIRA, 1, "Spike", "v-7", [
				{ level: 1, id: TEAM_A },
				{ level: 1, id: TEAM_B },
			]),
		);
		expect(getReaders).toHaveBeenCalledWith(JIRA, 1, "Spike");
	});

	it("opens the sub-tab of the connection a link names", async () => {
		openConnectionMapping(
			{ getMapping: vi.fn(mappingOf) },
			{
				path: `/settings/organization/connection-mapping?connection=${LINEAR}`,
			},
		);

		expect(
			await screen.findByText("Linear does not use types; nothing to map."),
		).toBeVisible();
		expect(screen.getByRole("tab", { name: "Linear" })).toHaveAttribute(
			"aria-selected",
			"true",
		);
	});

	it("offers the connection's own Additional Fields for a level default, and reads the mapping again once it is saved", async () => {
		const [jira] = theConnections();
		jira.additionalFieldDefinitions = [
			{ id: 31, displayName: "Blocked by", reference: "customfield_31" },
		];
		const getMapping = vi.fn().mockResolvedValue({
			...theJiraMapping,
			levels: [
				theJiraMapping.levels[0],
				{ ...theJiraMapping.levels[1], defaults: { dependencyField: null } },
			],
		});
		openConnectionMapping({ getMapping }, { connections: [jira] });

		fireEvent.click(
			await screen.findByRole("button", { name: "Edit Dependency" }),
		);
		fireEvent.mouseDown(screen.getByRole("combobox", { name: "Dependency" }));
		fireEvent.click(await screen.findByRole("option", { name: "Blocked by" }));
		fireEvent.click(screen.getByRole("button", { name: "Save" }));
		fireEvent.click(await screen.findByRole("button", { name: "Save only" }));

		await waitFor(() => expect(getMapping).toHaveBeenCalledTimes(2));
	});

	it("says a Linear connection has nothing to map, with no chips and no + Add type", async () => {
		openConnectionMapping({ getMapping: vi.fn(mappingOf) });
		await theWholeMappingIsShown();

		fireEvent.click(screen.getByRole("tab", { name: "Linear" }));

		expect(
			await screen.findByText("Linear does not use types; nothing to map."),
		).toBeVisible();
		expect(theAddTypeButtons()).toHaveLength(0);
		expect(screen.queryByText("Spike")).toBeNull();
	});

	it("shows a lone spinner, never an empty mapping, while the mapping is on its way", async () => {
		const getMapping = vi.fn(aMappingThatNeverArrives);
		openConnectionMapping({ getMapping });

		await waitFor(() => expect(getMapping).toHaveBeenCalledWith(JIRA));
		// One for the connection's Additional Fields, one for its mapping.
		expect(screen.getAllByRole("progressbar")).toHaveLength(2);
		expect(theAddTypeButtons()).toHaveLength(0);
		expect(screen.queryByText(COULD_NOT_LOAD)).toBeNull();
	});

	it("says it could not load the mapping, never an empty one, and shows it after Try again", async () => {
		const getMapping = vi
			.fn<IConnectionMappingService["getMapping"]>()
			.mockRejectedValueOnce(new Error("the call failed"))
			.mockImplementation(mappingOf);
		openConnectionMapping({ getMapping });

		expect(await screen.findByText(COULD_NOT_LOAD)).toBeVisible();
		expect(theAddTypeButtons()).toHaveLength(0);
		fireEvent.click(screen.getByRole("button", { name: "Try again" }));

		await theWholeMappingIsShown();
		expect(screen.queryByText(COULD_NOT_LOAD)).toBeNull();
	});

	it("is not offered to a person who is no System Admin, and reads no mapping for them", async () => {
		const getMapping = vi.fn(mappingOf);
		const { rbacService } = openConnectionMapping(
			{ getMapping },
			{ isSystemAdmin: false },
		);

		await waitFor(() =>
			expect(rbacService.getAuthorizationSummary).toHaveBeenCalled(),
		);
		expect(
			screen.queryByRole("tab", { name: "Connection mapping" }),
		).toBeNull();
		expect(getMapping).not.toHaveBeenCalled();
	});
});
