import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import { createElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { LEVEL_ABOVE_THE_LEAF_UNITS } from "../../../models/Mapping/UnitLevel";
import type { IPortfolioSettings } from "../../../models/Portfolio/PortfolioSettings";
import type { ITeam } from "../../../models/Team/Team";
import {
	type IWorkTrackingSystemConnection,
	WorkTrackingSystemConnection,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockLicensingService,
	createMockPortfolioService,
	createMockSuggestionService,
	createMockTeamService,
	createMockUnitService,
} from "../../../tests/MockApiServiceProvider";
import { pastTheAutosaveDelay } from "../../../tests/pastTheAutosaveDelay";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import { createMockProjectSettings } from "../../../tests/TestDataProvider";
import ModifyUpperUnitSettings from "./ModifyUpperUnitSettings";

vi.mock("./PortfolioSizeNote", () => ({ default: () => null }));

// The wizards are heavy to load and play no part in what is read here.
vi.mock("../../DataRetrievalWizards", () => ({
	getWizardsForSystem: () => [],
}));

const realGeneralSettings = vi.hoisted(() => ({
	component: null as React.ComponentType<Record<string, unknown>> | null,
}));

vi.mock("../BaseSettings/GeneralSettingsComponent", () => {
	const Fake = ({
		onSettingsChange,
		onWorkTrackingSystemChange,
		onNewWorkTrackingSystemConnectionAdded,
		showWorkTrackingSystemSelection,
	}: {
		onSettingsChange: (key: keyof IPortfolioSettings, value: string) => void;
		onWorkTrackingSystemChange?: (
			event: React.ChangeEvent<{ value: unknown }>,
		) => void;
		onNewWorkTrackingSystemConnectionAdded?: (
			connection: IWorkTrackingSystemConnection,
		) => void;
		showWorkTrackingSystemSelection?: boolean;
	}) => (
		<div>
			<div>GeneralSettingsComponent</div>
			<button type="button" onClick={() => onSettingsChange("name", "value")}>
				Change General
			</button>
			{showWorkTrackingSystemSelection && (
				<>
					<button
						type="button"
						onClick={() =>
							onWorkTrackingSystemChange?.({
								target: { value: "System 2" },
							} as React.ChangeEvent<{ value: unknown }>)
						}
					>
						Change Work Tracking System
					</button>
					<button
						type="button"
						onClick={() =>
							onNewWorkTrackingSystemConnectionAdded?.({
								id: 1,
								name: "New System",
								workTrackingSystem: "Jira",
								options: [],
								authenticationMethodKey: "jira.cloud",
								additionalFieldDefinitions: [],
								writeBackMappingDefinitions: [],
								workTrackingSystemGetDataRetrievalDisplayName: () =>
									"JQL Query",
							} as IWorkTrackingSystemConnection)
						}
					>
						Add New Work Tracking System
					</button>
				</>
			)}
		</div>
	);
	return {
		__esModule: true,
		default: (props: React.ComponentProps<typeof Fake>) =>
			realGeneralSettings.component ? (
				createElement(realGeneralSettings.component, props)
			) : (
				<Fake {...props} />
			),
	};
});

vi.mock("../LoadingAnimation/LoadingAnimation", () => ({
	__esModule: true,
	default: ({
		isLoading,
		children,
	}: {
		isLoading: boolean;
		children: React.ReactNode;
	}) => <div>{isLoading ? "Loading..." : children}</div>,
}));

vi.mock("../WorkItemTypes/WorkItemTypesComponent", () => ({
	__esModule: true,
	default: ({
		onAddWorkItemType,
		usesItemTypes,
		onRemoveWorkItemType,
	}: {
		onAddWorkItemType: (type: string) => void;
		usesItemTypes?: boolean;
		onRemoveWorkItemType: (type: string) => void;
	}) => (
		<div>
			<div>WorkItemTypesComponent</div>
			{usesItemTypes === false && <div>Uses no item types</div>}
			<button type="button" onClick={() => onAddWorkItemType("New Work Item")}>
				Add Work Item
			</button>
			<button
				type="button"
				onClick={() => onRemoveWorkItemType("Existing Work Item")}
			>
				Remove Work Item
			</button>
		</div>
	),
}));

vi.mock("../StatesList/StatesList", () => ({
	__esModule: true,
	default: ({
		onAddToDoState,
		onRemoveToDoState,
		onAddDoingState,
		onRemoveDoingState,
		onAddDoneState,
		onRemoveDoneState,
	}: {
		onAddToDoState: (state: string) => void;
		onRemoveToDoState: (state: string) => void;
		onAddDoingState: (state: string) => void;
		onRemoveDoingState: (state: string) => void;
		onAddDoneState: (state: string) => void;
		onRemoveDoneState: (state: string) => void;
	}) => (
		<div>
			<div>StatesList</div>
			<button type="button" onClick={() => onAddToDoState("New ToDo")}>
				Add ToDo
			</button>
			<button type="button" onClick={() => onRemoveToDoState("Existing ToDo")}>
				Remove ToDo
			</button>
			<button type="button" onClick={() => onAddDoingState("New Doing")}>
				Add Doing
			</button>
			<button
				type="button"
				onClick={() => onRemoveDoingState("Existing Doing")}
			>
				Remove Doing
			</button>
			<button type="button" onClick={() => onAddDoneState("New Done")}>
				Add Done
			</button>
			<button type="button" onClick={() => onRemoveDoneState("Existing Done")}>
				Remove Done
			</button>
		</div>
	),
}));

vi.mock("../Tags/TagsComponent", () => ({
	__esModule: true,
	default: ({
		onAddTag,
		onRemoveTag,
	}: {
		onAddTag: (tag: string) => void;
		onRemoveTag: (tag: string) => void;
	}) => (
		<div>
			<div>TagsComponent</div>
			<button type="button" onClick={() => onAddTag("New Tag")}>
				Add Tag
			</button>
			<button type="button" onClick={() => onRemoveTag("Existing Tag")}>
				Remove Tag
			</button>
		</div>
	),
}));

vi.mock("../StateMappings/StateMappingsEditor", () => ({
	__esModule: true,
	default: ({
		onChange,
		refreshFailed,
		onReloadDependentData,
	}: {
		onChange: (mappings: { name: string; states: string[] }[]) => void;
		refreshFailed?: boolean;
		onReloadDependentData?: () => void;
	}) => (
		<div>
			<div>StateMappingsEditor</div>
			<button
				type="button"
				onClick={() => onChange([{ name: "Group", states: ["Active"] }])}
			>
				Change State Mapping
			</button>
			{refreshFailed && (
				<button type="button" onClick={() => onReloadDependentData?.()}>
					Reload now
				</button>
			)}
		</div>
	),
}));

const mockCanUpdatePortfolioData = vi.fn(() => true);

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		canCreateTeam: true,
		canUpdateTeamData: true,
		canCreatePortfolio: true,
		canUpdatePortfolioData: mockCanUpdatePortfolioData(),
		licenseStatus: {
			hasLicense: true,
			isValid: true,
			canUsePremiumFeatures: true,
		},
		maxTeamsWithoutPremium: 1,
		maxPortfoliosWithoutPremium: 1,
	}),
}));

const mockIsPortfolioAdmin = vi.fn(() => true);

vi.mock("../../../hooks/useRbac", () => ({
	useRbac: () => ({
		isLoading: false,
		isRbacEnabled: true,
		isSystemAdmin: false,
		canCreateTeam: true,
		canCreatePortfolio: true,
		isTeamAdmin: () => true,
		isPortfolioAdmin: mockIsPortfolioAdmin,
		summary: {
			isRbacEnabled: true,
			isSystemAdmin: false,
			canCreateTeam: true,
			canCreatePortfolio: true,
			adminTeamIds: [],
			adminPortfolioIds: [],
		},
	}),
}));

describe("ModifyUpperUnitSettings", () => {
	const mockGetWorkTrackingSystems = vi.fn();
	const mockGetProjectSettings = vi.fn();
	const mockGetAllTeams = vi.fn();
	const mockSaveProjectSettings = vi.fn();
	const mockValidateProjectSettings = vi.fn();

	const mockLicensingService = createMockLicensingService();
	const mockSuggestionService = createMockSuggestionService();
	const mockTeamService = createMockTeamService();
	const mockPortfolioService = createMockPortfolioService();

	mockLicensingService.getLicenseStatus = vi.fn().mockResolvedValue({
		hasLicense: true,
		isValid: true,
		canUsePremiumFeatures: true,
	});
	mockTeamService.getTeams = vi.fn().mockResolvedValue([]);
	mockPortfolioService.getPortfolios = vi.fn().mockResolvedValue([]);
	mockSuggestionService.getStatesForProjects = vi.fn().mockResolvedValue({
		toDoStates: ["New", "Ready", "Backlog"],
		doingStates: ["Active", "In Progress", "In Review"],
		doneStates: ["Done", "Closed", "Completed"],
	});

	const mockUnitService = createMockUnitService();

	const mockApiServiceContext = createMockApiServiceContext({
		unitService: mockUnitService,
		licensingService: mockLicensingService,
		suggestionService: mockSuggestionService,
		teamService: mockTeamService,
		portfolioService: mockPortfolioService,
	});

	const MockApiServiceProvider = ({
		children,
	}: {
		children: React.ReactNode;
	}) => {
		return (
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				{children}
			</ApiServiceContext.Provider>
		);
	};

	const renderWithProvider = (component: React.ReactElement) => {
		return render(<MockApiServiceProvider>{component}</MockApiServiceProvider>);
	};

	const workTrackingSystems: IWorkTrackingSystemConnection[] = [
		{
			id: 1,
			name: "System 1",
			options: [],
			workTrackingSystem: "Jira",
			authenticationMethodKey: "jira.cloud",
			additionalFieldDefinitions: [],
			writeBackMappingDefinitions: [],
			workTrackingSystemGetDataRetrievalDisplayName: () => "JQL Query",
		},
		{
			id: 2,
			name: "System 2",
			options: [],
			workTrackingSystem: "AzureDevOps",
			authenticationMethodKey: "ado.pat",
			additionalFieldDefinitions: [],
			writeBackMappingDefinitions: [],
			workTrackingSystemGetDataRetrievalDisplayName: () => "WIQL Query",
		},
	];

	const teams: ITeam[] = [
		{
			id: 1,
			name: "Team 1",
			features: [],
			featureWip: 1,
			lastUpdated: new Date(),
			portfolios: [],
			remainingFeatures: 1,
			useFixedDatesForThroughput: false,
			throughputStartDate: new Date(
				new Date().setDate(new Date().getDate() - [1].length),
			),
			throughputEndDate: new Date(),
			tags: [],
			serviceLevelExpectationProbability: 0,
			serviceLevelExpectationRange: 0,
			systemWIPLimit: 0,
			workItemTypes: ["User Story", "Bug"],
			hasThroughputBlackoutOverlap: false,
			hasForecastFilter: false,
			refinementConfigured: false,
		},
		{
			id: 2,
			name: "Team 2",
			features: [],
			featureWip: 1,
			lastUpdated: new Date(),
			portfolios: [],
			remainingFeatures: 1,
			useFixedDatesForThroughput: false,
			throughputStartDate: new Date(
				new Date().setDate(new Date().getDate() - [1].length),
			),
			throughputEndDate: new Date(),
			tags: [],
			serviceLevelExpectationProbability: 0,
			serviceLevelExpectationRange: 0,
			systemWIPLimit: 0,
			workItemTypes: ["Task", "Feature"],
			hasThroughputBlackoutOverlap: false,
			hasForecastFilter: false,
			refinementConfigured: false,
		},
	];

	const projectSettings = createMockProjectSettings();

	afterEach(() => {
		vi.useRealTimers();
		realGeneralSettings.component = null;
	});

	beforeEach(() => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		mockGetWorkTrackingSystems.mockClear();
		mockGetProjectSettings.mockClear();
		mockGetAllTeams.mockClear();
		mockSaveProjectSettings.mockClear();
		mockValidateProjectSettings.mockClear();

		mockGetWorkTrackingSystems.mockResolvedValue(workTrackingSystems);
		mockGetProjectSettings.mockResolvedValue(projectSettings);
		mockGetAllTeams.mockResolvedValue(teams);
		mockCanUpdatePortfolioData.mockReturnValue(true);
		mockSaveProjectSettings.mockResolvedValue(undefined);
		mockUnitService.refreshUnit = vi.fn().mockResolvedValue(undefined);
	});

	it("a connection read from the summary is selected and saved by its id", async () => {
		const actual = await vi.importActual<
			typeof import("../BaseSettings/GeneralSettingsComponent")
		>("../BaseSettings/GeneralSettingsComponent");
		realGeneralSettings.component =
			actual.default as unknown as React.ComponentType<Record<string, unknown>>;
		// The shape getConnectionSummaries returns: no options and no authentication fields.
		const summaryConnection = new WorkTrackingSystemConnection({
			id: 7,
			name: "Summary Jira",
			workTrackingSystem: "Jira",
			options: [],
			additionalFieldDefinitions: [],
			defaults: {},
			supportedDefaults: [],
		});
		// A second connection, because with only one there is nothing to choose and the field is hidden.
		const otherConnection = new WorkTrackingSystemConnection({
			id: 8,
			name: "Other Jira",
			workTrackingSystem: "Jira",
			options: [],
			additionalFieldDefinitions: [],
			defaults: {},
			supportedDefaults: [],
		});
		mockGetWorkTrackingSystems.mockResolvedValue([
			summaryConnection,
			otherConnection,
		]);
		mockGetProjectSettings.mockResolvedValue({
			...createMockProjectSettings(),
			workTrackingSystemConnectionId: 7,
		});
		renderWithProvider(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);
		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);

		expect(
			screen.getByRole("combobox", { name: /^Select / }),
		).toHaveTextContent("Summary Jira");

		fireEvent.change(screen.getByLabelText("Name"), {
			target: { value: "Renamed" },
		});

		await waitFor(() =>
			expect(mockSaveProjectSettings).toHaveBeenCalledWith(
				expect.objectContaining({ workTrackingSystemConnectionId: 7 }),
			),
		);
	});

	it("renders loading state initially", () => {
		renderWithProvider(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);

		expect(screen.getByText("Loading...")).toBeInTheDocument();
	});

	it("renders components correctly after loading", async () => {
		renderWithProvider(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);

		expect(screen.getByText("Modify Project Settings")).toBeInTheDocument();
		expect(screen.getByText("GeneralSettingsComponent")).toBeInTheDocument();
		expect(screen.getByText("WorkItemTypesComponent")).toBeInTheDocument();
		expect(screen.getByText("StatesList")).toBeInTheDocument();
		expect(screen.getByText("Change Work Tracking System")).toBeInTheDocument();
		expect(screen.getByText("Cycle Times")).toBeInTheDocument();
	});

	it("handles project settings change", async () => {
		render(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);

		fireEvent.click(screen.getByText("Change General"));
		expect(screen.getByText("GeneralSettingsComponent")).toBeInTheDocument();
	});

	it("handles adding and removing work item types", async () => {
		render(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);

		fireEvent.click(screen.getByText("Add Work Item"));
		fireEvent.click(screen.getByText("Remove Work Item"));

		expect(screen.getByText("WorkItemTypesComponent")).toBeInTheDocument();
	});

	it("handles adding and removing states", async () => {
		render(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);

		fireEvent.click(screen.getByText("Add ToDo"));
		fireEvent.click(screen.getByText("Remove ToDo"));
		fireEvent.click(screen.getByText("Add Doing"));
		fireEvent.click(screen.getByText("Remove Doing"));
		fireEvent.click(screen.getByText("Add Done"));
		fireEvent.click(screen.getByText("Remove Done"));

		expect(screen.getByText("StatesList")).toBeInTheDocument();
	});

	it("handles work tracking system change", async () => {
		render(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);

		fireEvent.click(screen.getByText("Change Work Tracking System"));
		fireEvent.click(screen.getByText("Add New Work Tracking System"));

		expect(screen.getByText("GeneralSettingsComponent")).toBeInTheDocument();
		await waitFor(() =>
			expect(mockSaveProjectSettings).toHaveBeenCalledWith(
				expect.objectContaining({ workTrackingSystemConnectionId: 2 }),
			),
		);
	});

	it("auto-saves a valid portfolio field change after the debounce window", async () => {
		render(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);

		fireEvent.click(screen.getByText("Change General"));

		await waitFor(() => expect(mockSaveProjectSettings).toHaveBeenCalled());
	});

	it("does not render a Save button", async () => {
		render(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);

		expect(screen.queryByText("Validate")).not.toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: "Save" }),
		).not.toBeInTheDocument();
	});

	it("suppresses auto-save when portfolio data updates are not permitted", async () => {
		mockCanUpdatePortfolioData.mockReturnValue(false);

		render(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);

		fireEvent.click(screen.getByText("Change General"));
		await pastTheAutosaveDelay();

		expect(mockSaveProjectSettings).not.toHaveBeenCalled();
	});

	it("a caller that switches saving off says why, whatever the license allows", async () => {
		render(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
				disableSave={true}
				notSavedReason="the copy has no name yet"
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);
		expect(
			screen.getByText("Not saved: the copy has no name yet"),
		).toBeInTheDocument();

		fireEvent.click(screen.getByText("Change General"));
		await pastTheAutosaveDelay();

		expect(mockSaveProjectSettings).not.toHaveBeenCalled();
	});

	it("a caller that leaves saving on is not stopped by the license", async () => {
		mockCanUpdatePortfolioData.mockReturnValue(false);

		render(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
				disableSave={false}
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);
		fireEvent.click(screen.getByText("Change General"));

		await waitFor(() => expect(mockSaveProjectSettings).toHaveBeenCalled());
	});

	it("refreshes dependent portfolio data after a valid state-mapping change", async () => {
		renderWithProvider(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);

		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);

		fireEvent.click(screen.getByText("Change State Mapping"));

		await waitFor(() => expect(mockSaveProjectSettings).toHaveBeenCalled());
		await waitFor(() =>
			expect(mockUnitService.refreshUnit).toHaveBeenCalledWith(
				2,
				projectSettings.id,
			),
		);
	});

	const scenarios = [
		{ invalidValue: "Name", name: "" },
		{ invalidValue: "Work Item Query", dataRetrievalValue: "" },
	];

	for (const scenario of scenarios) {
		it(`does not auto-save when ${scenario.invalidValue} is invalid`, async () => {
			const invalidProjectSettings = {
				...projectSettings,
				...scenario,
			};

			mockGetProjectSettings.mockResolvedValue(invalidProjectSettings);
			mockGetAllTeams.mockResolvedValue(teams);

			render(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			fireEvent.click(screen.getByText("Add ToDo"));
			await pastTheAutosaveDelay();

			expect(mockSaveProjectSettings).not.toHaveBeenCalled();
		});
	}

	describe("Linear schema-driven behavior", () => {
		it("tells WorkItemTypesComponent the connector uses no item types when schema says isWorkItemTypesRequired is false", async () => {
			const linearPortfolioSettings = {
				...projectSettings,
				dataRetrievalSchema: {
					key: "linear.projects",
					displayLabel: "Linear Projects",
					inputKind: "none" as const,
					isRequired: false,
					isWorkItemTypesRequired: false,
					wizardHint: null,
				},
			};

			mockGetProjectSettings.mockResolvedValue(linearPortfolioSettings);

			renderWithProvider(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			expect(screen.getByText("Uses no item types")).toBeInTheDocument();
		});

		it("validates successfully without work item types and data retrieval value for Linear portfolio", async () => {
			const linearPortfolioSettings = {
				...projectSettings,
				workItemTypes: [],
				dataRetrievalValue: "",
				dataRetrievalSchema: {
					key: "linear.projects",
					displayLabel: "Linear Projects",
					inputKind: "none" as const,
					isRequired: false,
					isWorkItemTypesRequired: false,
					wizardHint: null,
				},
			};

			mockGetProjectSettings.mockResolvedValue(linearPortfolioSettings);
			mockValidateProjectSettings.mockResolvedValue(true);

			renderWithProvider(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			fireEvent.click(screen.getByText("Change General"));

			await waitFor(() => expect(mockSaveProjectSettings).toHaveBeenCalled());
		});
	});

	describe("staleness relocated to Flow Metrics", () => {
		it("surfaces the staleness threshold in Flow Metrics Configuration, not a standalone Flow Signals group", async () => {
			mockGetProjectSettings.mockResolvedValue({
				...projectSettings,
				stalenessThresholdDays: 14,
			});

			renderWithProvider(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			expect(screen.queryByText("Flow Signals")).not.toBeInTheDocument();
			expect(
				screen.getByText("Flow Metrics Configuration"),
			).toBeInTheDocument();
			expect(screen.getByLabelText("Staleness Threshold (days)")).toHaveValue(
				14,
			);
		});

		it("hides the staleness field when the threshold is 0 (opt-in off)", async () => {
			mockGetProjectSettings.mockResolvedValue({
				...projectSettings,
				stalenessThresholdDays: 0,
			});

			renderWithProvider(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			expect(
				screen.queryByLabelText("Staleness Threshold (days)"),
			).not.toBeInTheDocument();
		});

		// The seed value is owner-specific wiring: ModifyUpperUnitSettings passes 14,
		// ModifyTeamSettings passes 5. FlowMetricsConfigurationComponent's own test
		// only proves it seeds with whatever it is handed, so the per-owner number
		// is only pinned here.
		it("seeds the revealed field with the portfolio default of 14 on opt-in", async () => {
			mockGetProjectSettings.mockResolvedValue({
				...projectSettings,
				stalenessThresholdDays: 0,
			});

			renderWithProvider(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			fireEvent.click(screen.getByLabelText("Set Staleness Threshold"));

			await waitFor(() =>
				expect(screen.getByLabelText("Staleness Threshold (days)")).toHaveValue(
					14,
				),
			);
		});
	});

	describe("blocked autosave feedback", () => {
		it("names the To Do States field when no To Do state is configured", async () => {
			mockGetProjectSettings.mockResolvedValue({
				...projectSettings,
				toDoStates: [],
			});

			renderWithProvider(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			const warning = await screen.findByTestId("settings-blocking-warning");
			expect(warning).toHaveTextContent("Add at least one To Do State");
		});

		it("holds back autosave while a new mapping is named after a Doing state it does not group", async () => {
			mockGetProjectSettings.mockResolvedValue({
				...projectSettings,
				doingStates: ["Group", "Active"],
				stateMappings: [],
			});

			render(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			fireEvent.click(screen.getByText("Change State Mapping"));

			expect(
				await screen.findByText(
					'Mapping "Group" has the same name as the Doing state "Group". Add "Group" to this mapping to group it, or choose another name.',
				),
			).toBeInTheDocument();
			await pastTheAutosaveDelay();
			expect(mockSaveProjectSettings).not.toHaveBeenCalled();
		});

		it("saves an unrelated edit although a stored mapping is named after a state another mapping groups", async () => {
			mockGetProjectSettings.mockResolvedValue({
				...projectSettings,
				doingStates: ["In Progress", "Group", "In Arbeit"],
				stateMappings: [
					{ name: "Group", states: ["In Arbeit"] },
					{ name: "In Arbeit", states: ["Review"] },
				],
			});

			render(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			fireEvent.click(screen.getByText("Change General"));

			await waitFor(() =>
				expect(mockSaveProjectSettings).toHaveBeenCalledWith(
					expect.objectContaining({
						stateMappings: [
							{ name: "Group", states: ["In Arbeit"] },
							{ name: "In Arbeit", states: ["Review"] },
						],
					}),
				),
			);
			expect(
				screen.queryByTestId("settings-blocking-warning"),
			).not.toBeInTheDocument();
		});

		it("holds back autosave while a new mapping's state sits in two categories", async () => {
			mockGetProjectSettings.mockResolvedValue({
				...projectSettings,
				doingStates: ["Active"],
				doneStates: ["Active"],
				stateMappings: [],
			});

			render(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			fireEvent.click(screen.getByText("Change State Mapping"));

			expect(
				await screen.findByText(
					'Mapping "Group" groups "Active", which is in both Doing and Done. Keep a mapping\'s states in one category.',
				),
			).toBeInTheDocument();
			await pastTheAutosaveDelay();
			expect(mockSaveProjectSettings).not.toHaveBeenCalled();
		});

		it("holds back autosave while a mapping's name hides one of its states in To Do", async () => {
			mockGetProjectSettings.mockResolvedValue({
				...projectSettings,
				toDoStates: ["Group", "Active"],
				doingStates: ["In Progress"],
				stateMappings: [],
			});

			render(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			fireEvent.click(screen.getByText("Change State Mapping"));

			expect(
				await screen.findByText(
					'Mapping "Group" has the same name as the To Do state "Group". Choose another name.',
				),
			).toBeInTheDocument();
			await pastTheAutosaveDelay();
			expect(mockSaveProjectSettings).not.toHaveBeenCalled();
		});

		it("holds back autosave while two complete mappings share a source state", async () => {
			mockGetProjectSettings.mockResolvedValue({
				...projectSettings,
				stateMappings: [
					{ name: "First", states: ["Review"] },
					{ name: "Second", states: ["Review"] },
				],
			});

			render(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			fireEvent.click(screen.getByText("Change General"));

			const warning = await screen.findByTestId("settings-blocking-warning");
			expect(
				within(warning).getByText(
					'Source state "Review" is used in multiple mappings.',
				),
			).toBeInTheDocument();
			await pastTheAutosaveDelay();
			expect(mockSaveProjectSettings).not.toHaveBeenCalled();
		});

		it("shows no warning for a mapping row still being filled in, and other edits still save", async () => {
			mockGetProjectSettings.mockResolvedValue({
				...projectSettings,
				stateMappings: [
					{ name: "First", states: ["Review"] },
					{ name: "", states: [] },
				],
			});

			render(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			fireEvent.click(screen.getByText("Change General"));

			await waitFor(() =>
				expect(mockSaveProjectSettings).toHaveBeenCalledWith(
					expect.objectContaining({
						stateMappings: [{ name: "First", states: ["Review"] }],
					}),
				),
			);
			expect(
				screen.queryByTestId("settings-blocking-warning"),
			).not.toBeInTheDocument();
		});

		it("renders no warning while the form can be saved", async () => {
			renderWithProvider(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);

			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			expect(
				screen.queryByTestId("settings-blocking-warning"),
			).not.toBeInTheDocument();
		});
	});

	it("a Portfolio following the Portfolios' Estimation default shows it, and picking a field of its own saves that choice", async () => {
		mockGetWorkTrackingSystems.mockResolvedValue([
			{
				...workTrackingSystems[0],
				additionalFieldDefinitions: [
					{ id: 23, displayName: "Story Points", reference: "customfield_3" },
				],
				defaults: {
					estimationForPortfolios: {
						additionalFieldDefinitionId: 23,
						unit: "Points",
						useNonNumericEstimation: false,
						estimationCategoryValues: [],
					},
				},
			},
		]);
		mockGetProjectSettings.mockResolvedValue({
			...createMockProjectSettings(),
			workTrackingSystem: "Jira",
			estimationSource: "ConnectionDefault",
		});
		renderWithProvider(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);
		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);
		fireEvent.click(screen.getByText("Estimation"));

		const estimationField = screen.getByRole("combobox", {
			name: "Estimation Field",
		});
		expect(estimationField).toHaveTextContent(
			"Connection default (Story Points, Points)",
		);

		fireEvent.mouseDown(estimationField);
		fireEvent.click(
			within(screen.getByRole("listbox")).getByRole("option", {
				name: "Story Points",
			}),
		);

		await waitFor(() =>
			expect(mockSaveProjectSettings).toHaveBeenCalledWith(
				expect.objectContaining({
					estimationSource: "Own",
					estimationAdditionalFieldDefinitionId: 23,
				}),
			),
		);
	});

	describe("a Portfolio on Azure DevOps that follows the connection's Parent sources", () => {
		const givenThePortfolioFollowsTheDefault = async (
			theOtherConnection: Partial<IWorkTrackingSystemConnection> = {},
		) => {
			mockGetWorkTrackingSystems.mockResolvedValue([
				{
					...workTrackingSystems[0],
					workTrackingSystem: "AzureDevOps",
					additionalFieldDefinitions: [
						{ id: 21, displayName: "Parent Link", reference: "customfield_1" },
						{ id: 22, displayName: "Caused by", reference: "customfield_2" },
					],
				},
				{ ...workTrackingSystems[1], ...theOtherConnection },
			]);
			mockGetProjectSettings.mockResolvedValue({
				...createMockProjectSettings(),
				workTrackingSystem: "AzureDevOps",
				parentOverrideSource: "ConnectionDefault",
				parentSources: [
					{ kind: "AdditionalField", additionalFieldDefinitionId: 21 },
					{ kind: "TrackerParent" },
				],
				parentSourcesDefault: [
					{ kind: "AdditionalField", additionalFieldDefinitionId: 21 },
					{ kind: "TrackerParent" },
				],
			});

			renderWithProvider(
				<ModifyUpperUnitSettings
					level={LEVEL_ABOVE_THE_LEAF_UNITS}
					title="Modify Project Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getProjectSettings={mockGetProjectSettings}
					getAllTeams={mockGetAllTeams}
					saveProjectSettings={mockSaveProjectSettings}
					validateProjectSettings={mockValidateProjectSettings}
				/>,
			);
			await waitFor(() =>
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
			);

			const advanced = screen
				.getByText("Advanced Configuration")
				.closest(".MuiCard-root") as HTMLElement;
			fireEvent.click(within(advanced).getByLabelText("toggle"));
		};

		it("shows the followed list in words, with Parent (default) named as such", async () => {
			await givenThePortfolioFollowsTheDefault();

			expect(
				screen.getByRole("radio", {
					name: "Connection default: Parent Link, then Parent (default)",
				}),
			).toBeChecked();
			expect(
				screen.queryByRole("combobox", { name: "Parent sources" }),
			).toBeNull();
		});

		it("switching to a connection whose tracker reads no parent sources shows no Parent sources", async () => {
			await givenThePortfolioFollowsTheDefault({
				workTrackingSystem: "Linear",
			});
			expect(screen.getByText("Parent sources")).toBeInTheDocument();

			fireEvent.click(screen.getByText("Change Work Tracking System"));

			await waitFor(() =>
				expect(screen.queryByText("Parent sources")).not.toBeInTheDocument(),
			);
			expect(screen.queryByRole("radio")).not.toBeInTheDocument();
		});
	});

	it("a Portfolio on Jira saves the whole list when one source is moved, and not the old field", async () => {
		mockGetWorkTrackingSystems.mockResolvedValue([
			{
				...workTrackingSystems[0],
				additionalFieldDefinitions: [
					{ id: 21, displayName: "Program Ref", reference: "customfield_1" },
				],
			},
		]);
		mockGetProjectSettings.mockResolvedValue({
			...createMockProjectSettings(),
			workTrackingSystem: "Jira",
			parentOverrideSource: "Own",
			parentOverrideAdditionalFieldDefinitionId: 21,
			parentSources: [
				{ kind: "TrackerParent" },
				{ kind: "AdditionalField", additionalFieldDefinitionId: 21 },
			],
		});

		renderWithProvider(
			<ModifyUpperUnitSettings
				level={LEVEL_ABOVE_THE_LEAF_UNITS}
				title="Modify Project Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getProjectSettings={mockGetProjectSettings}
				getAllTeams={mockGetAllTeams}
				saveProjectSettings={mockSaveProjectSettings}
				validateProjectSettings={mockValidateProjectSettings}
			/>,
		);
		await waitFor(() =>
			expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
		);
		const advanced = screen
			.getByText("Advanced Configuration")
			.closest(".MuiCard-root") as HTMLElement;
		fireEvent.click(within(advanced).getByLabelText("toggle"));

		fireEvent.click(screen.getByLabelText("Move Program Ref up"));

		await waitFor(() => expect(mockSaveProjectSettings).toHaveBeenCalled());
		const saved = mockSaveProjectSettings.mock.lastCall?.[0];
		expect(saved.parentSources).toEqual([
			{ kind: "AdditionalField", additionalFieldDefinitionId: 21 },
			{ kind: "TrackerParent" },
		]);
		expect(saved).not.toHaveProperty(
			"parentOverrideAdditionalFieldDefinitionId",
		);
	});

	describe.each([
		{
			group: "Default Feature Size",
			field: "Size Estimate Field",
			theDefault: "sizeEstimateFieldForPortfolios",
			following: {
				sizeEstimateSource: "ConnectionDefault",
				sizeEstimateDefaultName: "T-Shirt Size",
				sizeEstimateAdditionalFieldDefinitionId: 21,
			},
		},
		{
			group: "Dependency Settings",
			field: "Dependency Field",
			theDefault: "dependencyFieldForPortfolios",
			following: {
				dependencyFieldSource: "ConnectionDefault",
				dependencyFieldDefaultName: "T-Shirt Size",
				dependencyOverrideAdditionalFieldDefinitionId: 21,
			},
		},
		{
			group: "Ownership Settings",
			field: "Feature Owner Field",
			theDefault: "featureOwnerFieldForPortfolios",
			following: {
				featureOwnerSource: "ConnectionDefault",
				featureOwnerDefaultName: "T-Shirt Size",
				featureOwnerAdditionalFieldDefinitionId: 21,
			},
		},
	] as const)(
		"a Portfolio that follows the connection's $field",
		({ group, field, theDefault, following }) => {
			it("switching the connection shows the default of the connection now chosen", async () => {
				mockGetWorkTrackingSystems.mockResolvedValue([
					{
						...workTrackingSystems[0],
						additionalFieldDefinitions: [
							{
								id: 21,
								displayName: "T-Shirt Size",
								reference: "customfield_1",
							},
						],
					},
					{
						...workTrackingSystems[1],
						additionalFieldDefinitions: [
							{ id: 31, displayName: "Effort", reference: "System.Effort" },
						],
						defaults: { [theDefault]: 31 },
					},
				]);
				mockGetProjectSettings.mockResolvedValue({
					...createMockProjectSettings(),
					workTrackingSystem: "Jira",
					...following,
				});
				renderWithProvider(
					<ModifyUpperUnitSettings
						level={LEVEL_ABOVE_THE_LEAF_UNITS}
						title="Modify Project Settings"
						getWorkTrackingSystems={mockGetWorkTrackingSystems}
						getProjectSettings={mockGetProjectSettings}
						getAllTeams={mockGetAllTeams}
						saveProjectSettings={mockSaveProjectSettings}
						validateProjectSettings={mockValidateProjectSettings}
					/>,
				);
				await waitFor(() =>
					expect(screen.queryByText("Loading...")).not.toBeInTheDocument(),
				);
				const section = screen
					.getByText(group)
					.closest(".MuiCard-root") as HTMLElement;
				fireEvent.click(within(section).getByLabelText("toggle"));
				const dropdown = screen.getByRole("combobox", { name: field });
				expect(dropdown).toHaveTextContent(
					/^Connection default \(T-Shirt Size\)$/,
				);

				fireEvent.click(screen.getByText("Change Work Tracking System"));

				await waitFor(() =>
					expect(dropdown).toHaveTextContent(/^Connection default \(Effort\)$/),
				);
			});
		},
	);
});
