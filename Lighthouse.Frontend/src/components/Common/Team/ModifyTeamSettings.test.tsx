import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import { createElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { IBaseSettings } from "../../../models/Common/BaseSettings";
import type { ITeamSettings } from "../../../models/Team/TeamSettings";
import {
	type IWorkTrackingSystemConnection,
	WorkTrackingSystemConnection,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	ApiServiceContext,
	type IApiServiceContext,
} from "../../../services/Api/ApiServiceContext";
import type { ITeamService } from "../../../services/Api/TeamService";
import type { IUnitService } from "../../../services/Api/UnitService";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { pastTheAutosaveDelay } from "../../../tests/pastTheAutosaveDelay";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import { createMockTeamSettings } from "../../../tests/TestDataProvider";
import ModifyTeamSettings from "./ModifyTeamSettings";

vi.mock("../../../pages/Common/AdvancedInputs/AdvancedInputs.tsx", () => ({
	__esModule: true,
	default: ({
		onSettingsChange,
		connection,
		parentOverrideDefault,
	}: {
		onSettingsChange: (key: keyof IBaseSettings, value: string) => void;
		connection?: IWorkTrackingSystemConnection | null;
		parentOverrideDefault?: string;
	}) => (
		<div>
			<div>AdvancedInputsComponent</div>
			<div>{`Default ${parentOverrideDefault} of ${connection?.name}`}</div>
			<button type="button" onClick={() => onSettingsChange("name", "value")}>
				Change Advanced
			</button>
		</div>
	),
}));

// The wizards are heavy to load and play no part in what is read here.
vi.mock("../../DataRetrievalWizards", () => ({
	getWizardsForSystem: () => [],
}));

const realGeneralSettings = vi.hoisted(() => ({
	component: null as React.ComponentType<Record<string, unknown>> | null,
}));

vi.mock(
	"../../../components/Common/BaseSettings/GeneralSettingsComponent.tsx",
	() => {
		const Fake = ({
			onSettingsChange,
			onWorkTrackingSystemChange,
			onNewWorkTrackingSystemConnectionAdded,
			showWorkTrackingSystemSelection,
		}: {
			onSettingsChange: (key: keyof ITeamSettings, value: string) => void;
			onWorkTrackingSystemChange?: (
				event: React.ChangeEvent<{ value: unknown }>,
			) => void;
			onNewWorkTrackingSystemConnectionAdded?: (
				connection: IWorkTrackingSystemConnection,
			) => void;
			showWorkTrackingSystemSelection?: boolean;
		}) => (
			<div>
				<div>GeneralInputsComponent</div>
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
									options: [],
									writeBackMappingDefinitions: [],
									workTrackingSystem: "Linear",
									authenticationMethodKey: "linear.apikey",
									workTrackingSystemGetDataRetrievalDisplayName: () =>
										"Linear Team",
									additionalFieldDefinitions: [],
								})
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
	},
);

vi.mock("../LoadingAnimation/LoadingAnimation", () => ({
	__esModule: true,
	default: ({
		isLoading,
		hasError,
		children,
	}: {
		isLoading: boolean;
		hasError?: boolean;
		children: React.ReactNode;
	}) => {
		if (isLoading) return <div>Loading...</div>;
		if (hasError) return <div>Error loading data. Please try again later.</div>;
		return <div>{children}</div>;
	},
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

describe("ModifyTeamSettings", () => {
	const mockGetWorkTrackingSystems = vi.fn();
	const mockGetTeamSettings = vi.fn();
	const mockSaveTeamSettings = vi.fn();
	const mockValidateTeamSettings = vi.fn();
	const mockUpdateTeamData = vi.fn();

	const teamSettings = createMockTeamSettings();
	teamSettings.id = 1;
	teamSettings.name = "Test Team";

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

	const renderModifyTeamSettings = async () => {
		const context: IApiServiceContext = createMockApiServiceContext({
			teamService: {
				getForecastFilterSchema: vi.fn().mockResolvedValue(null),
			} as unknown as ITeamService,
			unitService: {
				refreshUnit: mockUpdateTeamData,
			} as unknown as IUnitService,
		});

		render(
			<ApiServiceContext.Provider value={context}>
				<ModifyTeamSettings
					title="Modify Team Settings"
					getWorkTrackingSystems={mockGetWorkTrackingSystems}
					getTeamSettings={mockGetTeamSettings}
					saveTeamSettings={mockSaveTeamSettings}
					validateTeamSettings={mockValidateTeamSettings}
				/>
			</ApiServiceContext.Provider>,
		);

		// Wait for all async operations to complete
		await waitFor(
			() => {
				expect(screen.queryByText("Loading...")).not.toBeInTheDocument();
				expect(mockGetTeamSettings).toHaveBeenCalled();
				expect(mockGetWorkTrackingSystems).toHaveBeenCalled();
			},
			{ timeout: 3000 },
		);

		// Add a small delay to ensure state updates are processed
		await new Promise((resolve) => setTimeout(resolve, 0));
	};

	afterEach(() => {
		realGeneralSettings.component = null;
		vi.useRealTimers();
	});

	beforeEach(() => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		mockGetWorkTrackingSystems.mockClear();
		mockGetTeamSettings.mockClear();
		mockSaveTeamSettings.mockClear();
		mockValidateTeamSettings.mockClear();

		mockUpdateTeamData.mockClear();

		mockGetWorkTrackingSystems.mockResolvedValue(workTrackingSystems);
		mockGetTeamSettings.mockResolvedValue(teamSettings);
		mockSaveTeamSettings.mockResolvedValue(undefined);
		mockValidateTeamSettings.mockResolvedValue(true);
		mockUpdateTeamData.mockResolvedValue(undefined);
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
		mockGetTeamSettings.mockResolvedValue({
			...createMockTeamSettings(),
			workTrackingSystemConnectionId: 7,
		});
		await renderModifyTeamSettings();

		expect(
			screen.getByRole("combobox", { name: /^Select / }),
		).toHaveTextContent("Summary Jira");

		fireEvent.change(screen.getByLabelText("Name"), {
			target: { value: "Renamed" },
		});

		await waitFor(() =>
			expect(mockSaveTeamSettings).toHaveBeenCalledWith(
				expect.objectContaining({ workTrackingSystemConnectionId: 7 }),
			),
		);
	});

	it("renders loading state initially", () => {
		render(
			<ModifyTeamSettings
				title="Modify Team Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getTeamSettings={mockGetTeamSettings}
				saveTeamSettings={mockSaveTeamSettings}
				validateTeamSettings={mockValidateTeamSettings}
			/>,
		);

		expect(screen.getByText("Loading...")).toBeInTheDocument();
	});

	it("shows the could-not-load words when the settings cannot be fetched", async () => {
		mockGetTeamSettings.mockRejectedValue(new Error("offline"));

		render(
			<ModifyTeamSettings
				title="Modify Team Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getTeamSettings={mockGetTeamSettings}
				saveTeamSettings={mockSaveTeamSettings}
				validateTeamSettings={mockValidateTeamSettings}
			/>,
		);

		expect(
			await screen.findByText("Error loading data. Please try again later."),
		).toBeInTheDocument();
	});

	it("shows no Advanced Configuration, where the Parent sources sit, while the settings load or when they cannot be loaded", async () => {
		mockGetTeamSettings.mockReturnValueOnce(new Promise(() => undefined));
		const loading = render(
			<ModifyTeamSettings
				title="Modify Team Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getTeamSettings={mockGetTeamSettings}
				saveTeamSettings={mockSaveTeamSettings}
				validateTeamSettings={mockValidateTeamSettings}
			/>,
		);

		expect(screen.getByText("Loading...")).toBeInTheDocument();
		expect(
			screen.queryByText("AdvancedInputsComponent"),
		).not.toBeInTheDocument();
		loading.unmount();

		mockGetTeamSettings.mockRejectedValueOnce(new Error("offline"));
		render(
			<ModifyTeamSettings
				title="Modify Team Settings"
				getWorkTrackingSystems={mockGetWorkTrackingSystems}
				getTeamSettings={mockGetTeamSettings}
				saveTeamSettings={mockSaveTeamSettings}
				validateTeamSettings={mockValidateTeamSettings}
			/>,
		);

		expect(
			await screen.findByText("Error loading data. Please try again later."),
		).toBeInTheDocument();
		expect(
			screen.queryByText("AdvancedInputsComponent"),
		).not.toBeInTheDocument();
	});

	it("renders components correctly after loading", async () => {
		await renderModifyTeamSettings();

		expect(screen.getByText("Modify Team Settings")).toBeInTheDocument();
		expect(screen.getByText("GeneralInputsComponent")).toBeInTheDocument();
		expect(screen.getByText("WorkItemTypesComponent")).toBeInTheDocument();
		expect(screen.getByText("StatesList")).toBeInTheDocument();
		expect(screen.getByText("Change Work Tracking System")).toBeInTheDocument();
		expect(screen.getByText("AdvancedInputsComponent")).toBeInTheDocument();
	});

	it("handles team settings change", async () => {
		await renderModifyTeamSettings();

		fireEvent.click(screen.getByText("Change General"));
		fireEvent.click(screen.getByText("Change Advanced"));

		expect(screen.getByText("GeneralInputsComponent")).toBeInTheDocument();
		expect(screen.getByText("AdvancedInputsComponent")).toBeInTheDocument();
	});

	it("handles adding and removing work item types", async () => {
		await renderModifyTeamSettings();

		fireEvent.click(screen.getByText("Add Work Item"));
		fireEvent.click(screen.getByText("Remove Work Item"));

		expect(screen.getByText("WorkItemTypesComponent")).toBeInTheDocument();
	});

	it("handles adding and removing states", async () => {
		await renderModifyTeamSettings();

		fireEvent.click(screen.getByText("Add ToDo"));
		fireEvent.click(screen.getByText("Remove ToDo"));
		fireEvent.click(screen.getByText("Add Doing"));
		fireEvent.click(screen.getByText("Remove Doing"));
		fireEvent.click(screen.getByText("Add Done"));
		fireEvent.click(screen.getByText("Remove Done"));

		expect(screen.getByText("StatesList")).toBeInTheDocument();
	});

	it("handles work tracking system change", async () => {
		await renderModifyTeamSettings();

		fireEvent.click(screen.getByText("Change Work Tracking System"));
		fireEvent.click(screen.getByText("Add New Work Tracking System"));

		expect(screen.getByText("GeneralInputsComponent")).toBeInTheDocument();
		await waitFor(() =>
			expect(mockSaveTeamSettings).toHaveBeenCalledWith(
				expect.objectContaining({ workTrackingSystemConnectionId: 2 }),
			),
		);
	});

	it("a Team on Jira saves its Parent sources without the old field", async () => {
		mockGetTeamSettings.mockResolvedValueOnce({
			...createMockTeamSettings(),
			workTrackingSystemConnectionId: 1,
			parentOverrideAdditionalFieldDefinitionId: 7,
			parentSources: [{ kind: "TrackerParent" }],
		});
		await renderModifyTeamSettings();

		fireEvent.click(screen.getByText("Change Advanced"));

		await waitFor(() => expect(mockSaveTeamSettings).toHaveBeenCalled());
		const saved = mockSaveTeamSettings.mock.lastCall?.[0];
		expect(saved.parentSources).toEqual([{ kind: "TrackerParent" }]);
		expect(saved).not.toHaveProperty(
			"parentOverrideAdditionalFieldDefinitionId",
		);
	});

	it("the Parent sources read the Teams' default of the connection now chosen", async () => {
		await renderModifyTeamSettings();

		fireEvent.click(screen.getByText("Change Work Tracking System"));

		expect(
			await screen.findByText(/^Default parentOverrideForTeams of System 2$/),
		).toBeInTheDocument();
	});

	it("a Team following the Teams' Estimation default shows it, and picking a field of its own saves that choice", async () => {
		const storyPoints = {
			id: 13,
			displayName: "Story Points",
			reference: "customfield_10016",
		};
		mockGetWorkTrackingSystems.mockResolvedValueOnce([
			{
				...workTrackingSystems[0],
				additionalFieldDefinitions: [storyPoints],
				defaults: {
					estimationForTeams: {
						additionalFieldDefinitionId: 13,
						unit: "Points",
						useNonNumericEstimation: false,
						estimationCategoryValues: [],
					},
				},
			},
		]);
		mockGetTeamSettings.mockResolvedValueOnce({
			...createMockTeamSettings(),
			workTrackingSystemConnectionId: 1,
			estimationSource: "ConnectionDefault",
		});

		await renderModifyTeamSettings();
		fireEvent.click(screen.getByText("Estimation"));

		const estimationField = screen.getByRole("combobox", {
			name: "Estimation Field",
		});
		expect(estimationField).toHaveTextContent(
			"Connection default (Story Points, Points)",
		);

		fireEvent.mouseDown(estimationField);
		fireEvent.click(
			within(screen.getByRole("listbox")).getByText("Story Points"),
		);

		await waitFor(() =>
			expect(mockSaveTeamSettings).toHaveBeenCalledWith(
				expect.objectContaining({
					estimationSource: "Own",
					estimationAdditionalFieldDefinitionId: 13,
				}),
			),
		);
	});

	it("auto-saves a valid change after the debounce window", async () => {
		const validTeamSettings = createMockTeamSettings();
		mockGetTeamSettings.mockResolvedValueOnce(validTeamSettings);

		await renderModifyTeamSettings();

		fireEvent.click(screen.getByText("Add ToDo"));

		await waitFor(() => expect(mockSaveTeamSettings).toHaveBeenCalled());
	});

	it("does not auto-save while no field has been edited", async () => {
		const validTeamSettings = createMockTeamSettings();
		mockGetTeamSettings.mockResolvedValueOnce(validTeamSettings);

		await renderModifyTeamSettings();

		await pastTheAutosaveDelay();

		expect(mockSaveTeamSettings).not.toHaveBeenCalled();
	});

	it("does not render a Save button", async () => {
		await renderModifyTeamSettings();
		expect(screen.queryByText("Validate")).not.toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: "Save" }),
		).not.toBeInTheDocument();
	});

	const scenarios = [
		{ invalidValue: "Name", name: "" },
		{ invalidValue: "Throughput History", throughputHistory: 0 },
		{ invalidValue: "Feature WIP", featureWIP: undefined },
		{ invalidValue: "To Do States", toDoStates: [] },
		{ invalidValue: "Doing States", doingStates: [], doneStates: ["Done"] },
		{ invalidValue: "Done States", doneStates: [] },
		{ invalidValue: "Work Item Types", workItemTypes: [] },
	];

	for (const scenario of scenarios) {
		it(`does not auto-save when ${scenario.invalidValue} is invalid`, async () => {
			const invalidTeamSettings = {
				...teamSettings,
				...scenario,
			};

			mockGetTeamSettings.mockResolvedValueOnce(invalidTeamSettings);

			await renderModifyTeamSettings();

			fireEvent.click(screen.getByText("Remove ToDo"));
			await pastTheAutosaveDelay();

			expect(mockSaveTeamSettings).not.toHaveBeenCalled();
		});
	}

	it("auto-refreshes dependent metrics after a valid state-mapping change and offers one-click reload on refresh failure", async () => {
		const validTeamSettings = createMockTeamSettings();
		validTeamSettings.id = 42;
		validTeamSettings.stateMappings = [
			{ name: "In Review", states: ["Review"] },
			{ name: "Blocked", states: ["Waiting"] },
		];
		mockGetTeamSettings.mockResolvedValueOnce(validTeamSettings);

		await renderModifyTeamSettings();

		mockUpdateTeamData.mockClear();

		fireEvent.click(
			screen.getAllByRole("button", { name: "remove mapping" })[0],
		);

		await waitFor(() => expect(mockSaveTeamSettings).toHaveBeenCalled());
		await waitFor(() =>
			expect(mockUpdateTeamData).toHaveBeenCalledExactlyOnceWith(1, 42),
		);
		expect(
			screen.queryByRole("button", { name: "Reload now" }),
		).not.toBeInTheDocument();

		mockUpdateTeamData.mockRejectedValueOnce(new Error("refresh failed"));

		fireEvent.click(screen.getByRole("button", { name: "remove mapping" }));

		expect(
			await screen.findByRole("button", { name: "Reload now" }),
		).toBeInTheDocument();
	});

	describe("Linear schema-driven behavior", () => {
		it("tells WorkItemTypesComponent the connector uses no item types when schema says isWorkItemTypesRequired is false", async () => {
			const linearTeamSettings = {
				...createMockTeamSettings(),
				dataRetrievalSchema: {
					key: "linear.team",
					displayLabel: "Linear Team",
					inputKind: "wizard-select" as const,
					isRequired: true,
					isWorkItemTypesRequired: false,
					wizardHint: "linear-team-select",
				},
			};

			mockGetTeamSettings.mockResolvedValueOnce(linearTeamSettings);

			await renderModifyTeamSettings();

			expect(screen.getByText("Uses no item types")).toBeInTheDocument();
		});

		it("shows WorkItemTypesComponent when schema says isWorkItemTypesRequired is true", async () => {
			const jiraTeamSettings = {
				...createMockTeamSettings(),
				dataRetrievalSchema: {
					key: "jira.jql",
					displayLabel: "JQL Query",
					inputKind: "freetext" as const,
					isRequired: true,
					isWorkItemTypesRequired: true,
					wizardHint: "jira-team-wizard",
				},
			};

			mockGetTeamSettings.mockResolvedValueOnce(jiraTeamSettings);

			await renderModifyTeamSettings();

			expect(screen.getByText("WorkItemTypesComponent")).toBeInTheDocument();
		});

		it("auto-saves without work item types when schema says not required", async () => {
			const linearTeamSettings = {
				...createMockTeamSettings(),
				workItemTypes: [],
				dataRetrievalSchema: {
					key: "linear.team",
					displayLabel: "Linear Team",
					inputKind: "wizard-select" as const,
					isRequired: true,
					isWorkItemTypesRequired: false,
					wizardHint: "linear-team-select",
				},
			};

			mockGetTeamSettings.mockResolvedValueOnce(linearTeamSettings);

			await renderModifyTeamSettings();

			fireEvent.click(screen.getByText("Add ToDo"));

			await waitFor(() => expect(mockSaveTeamSettings).toHaveBeenCalled());
		});
	});

	describe("blocked autosave feedback", () => {
		it("names the work item types field when the schema requires them and none are set", async () => {
			mockGetTeamSettings.mockResolvedValueOnce({
				...createMockTeamSettings(),
				workItemTypes: [],
				dataRetrievalSchema: {
					key: "query",
					displayLabel: "Query",
					inputKind: "freetext" as const,
					isRequired: true,
					isWorkItemTypesRequired: true,
					wizardHint: "servicenow-team-wizard",
				},
			});

			await renderModifyTeamSettings();

			const warning = await screen.findByTestId("settings-blocking-warning");
			expect(warning).toHaveTextContent("Pick at least one Work Item Type");
		});

		it("holds back autosave while a mapping is named after a Doing state it does not group, and saves once it is renamed", async () => {
			mockGetTeamSettings.mockResolvedValueOnce({
				...createMockTeamSettings(),
				doingStates: ["In Arbeit", "In Progress"],
				stateMappings: [{ name: "Draft", states: ["In Progress"] }],
			});

			await renderModifyTeamSettings();

			fireEvent.change(screen.getByLabelText("Mapping Name"), {
				target: { value: "In Arbeit" },
			});

			const warning = await screen.findByTestId("settings-blocking-warning");
			expect(
				within(warning).getByText(
					'Mapping "In Arbeit" has the same name as the Doing state "In Arbeit". Add "In Arbeit" to this mapping to group it, or choose another name.',
				),
			).toBeInTheDocument();
			await pastTheAutosaveDelay();
			expect(mockSaveTeamSettings).not.toHaveBeenCalled();

			fireEvent.change(screen.getByLabelText("Mapping Name"), {
				target: { value: "Active Work" },
			});

			await waitFor(() =>
				expect(mockSaveTeamSettings).toHaveBeenCalledWith(
					expect.objectContaining({
						doingStates: ["In Arbeit", "In Progress"],
						stateMappings: [{ name: "Active Work", states: ["In Progress"] }],
					}),
				),
			);
			expect(
				screen.queryByTestId("settings-blocking-warning"),
			).not.toBeInTheDocument();
		});

		it("holds back autosave while a mapping's name hides one of its states in To Do, and saves once it is renamed", async () => {
			mockGetTeamSettings.mockResolvedValueOnce({
				...createMockTeamSettings(),
				toDoStates: ["In Arbeit", "In Progress"],
				doingStates: ["Active"],
				stateMappings: [{ name: "Draft", states: ["In Progress"] }],
			});

			await renderModifyTeamSettings();

			fireEvent.change(screen.getByLabelText("Mapping Name"), {
				target: { value: "In Arbeit" },
			});

			const warning = await screen.findByTestId("settings-blocking-warning");
			expect(
				within(warning).getByText(
					'Mapping "In Arbeit" has the same name as the To Do state "In Arbeit". Choose another name.',
				),
			).toBeInTheDocument();
			await pastTheAutosaveDelay();
			expect(mockSaveTeamSettings).not.toHaveBeenCalled();

			fireEvent.change(screen.getByLabelText("Mapping Name"), {
				target: { value: "Active Work" },
			});

			await waitFor(() =>
				expect(mockSaveTeamSettings).toHaveBeenCalledWith(
					expect.objectContaining({
						toDoStates: ["In Arbeit", "In Progress"],
						doingStates: ["Active"],
						stateMappings: [{ name: "Active Work", states: ["In Progress"] }],
					}),
				),
			);
		});

		it("holds back autosave while a mapping's name hides one of its states in Done, and saves once it is renamed", async () => {
			mockGetTeamSettings.mockResolvedValueOnce({
				...createMockTeamSettings(),
				doingStates: ["Active"],
				doneStates: ["In Arbeit", "In Progress"],
				stateMappings: [{ name: "Draft", states: ["In Progress"] }],
			});

			await renderModifyTeamSettings();

			fireEvent.change(screen.getByLabelText("Mapping Name"), {
				target: { value: "In Arbeit" },
			});

			const warning = await screen.findByTestId("settings-blocking-warning");
			expect(
				within(warning).getByText(
					'Mapping "In Arbeit" has the same name as the Done state "In Arbeit". Choose another name.',
				),
			).toBeInTheDocument();
			await pastTheAutosaveDelay();
			expect(mockSaveTeamSettings).not.toHaveBeenCalled();

			fireEvent.change(screen.getByLabelText("Mapping Name"), {
				target: { value: "Active Work" },
			});

			await waitFor(() =>
				expect(mockSaveTeamSettings).toHaveBeenCalledWith(
					expect.objectContaining({
						doneStates: ["In Arbeit", "In Progress"],
						doingStates: ["Active"],
						stateMappings: [{ name: "Active Work", states: ["In Progress"] }],
					}),
				),
			);
		});

		it("holds back autosave while a mapping is named after a state another mapping groups, and saves once it is renamed", async () => {
			mockGetTeamSettings.mockResolvedValueOnce({
				...createMockTeamSettings(),
				doingStates: ["In Progress", "In Arbeit"],
				stateMappings: [
					{ name: "Group", states: ["In Arbeit"] },
					{ name: "Draft", states: ["Review"] },
				],
			});

			await renderModifyTeamSettings();

			fireEvent.change(screen.getAllByLabelText("Mapping Name")[1], {
				target: { value: "In Arbeit" },
			});

			const warning = await screen.findByTestId("settings-blocking-warning");
			expect(
				within(warning).getByText(
					'Mapping "In Arbeit" has the same name as a state grouped by mapping "Group". Choose another name.',
				),
			).toBeInTheDocument();
			await pastTheAutosaveDelay();
			expect(mockSaveTeamSettings).not.toHaveBeenCalled();

			fireEvent.change(screen.getAllByLabelText("Mapping Name")[1], {
				target: { value: "Active Work" },
			});

			await waitFor(() =>
				expect(mockSaveTeamSettings).toHaveBeenCalledWith(
					expect.objectContaining({
						doingStates: ["In Progress", "In Arbeit"],
						stateMappings: [
							{ name: "Group", states: ["In Arbeit"] },
							{ name: "Active Work", states: ["Review"] },
						],
					}),
				),
			);
		});

		it("tells the user which source state is used in more than one mapping", async () => {
			mockGetTeamSettings.mockResolvedValueOnce({
				...createMockTeamSettings(),
				doingStates: ["Dev"],
				stateMappings: [
					{ name: "First", states: ["QA"] },
					{ name: "Second", states: ["QA"] },
				],
			});

			await renderModifyTeamSettings();

			expect(
				screen.getAllByText('Source state "QA" is used in multiple mappings.'),
			).toHaveLength(2);
		});

		it("holds back autosave while two complete mappings share a source state", async () => {
			mockGetTeamSettings.mockResolvedValueOnce({
				...createMockTeamSettings(),
				doingStates: ["Dev"],
				stateMappings: [
					{ name: "First", states: ["QA"] },
					{ name: "Second", states: ["QA"] },
				],
			});

			await renderModifyTeamSettings();

			fireEvent.click(screen.getByText("Add ToDo"));

			const warning = await screen.findByTestId("settings-blocking-warning");
			expect(
				within(warning).getByText(
					'Source state "QA" is used in multiple mappings.',
				),
			).toBeInTheDocument();
			await pastTheAutosaveDelay();
			expect(mockSaveTeamSettings).not.toHaveBeenCalled();
		});

		it("shows no warning for a mapping that was just added, and other edits still save", async () => {
			mockGetTeamSettings.mockResolvedValueOnce({
				...createMockTeamSettings(),
				stateMappings: [{ name: "First", states: ["Review"] }],
			});
			await renderModifyTeamSettings();

			fireEvent.click(screen.getByText("Add State Mapping"));
			fireEvent.click(screen.getByText("Add ToDo"));

			await waitFor(() =>
				expect(mockSaveTeamSettings).toHaveBeenCalledWith(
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
			await renderModifyTeamSettings();

			expect(
				screen.queryByTestId("settings-blocking-warning"),
			).not.toBeInTheDocument();
		});
	});

	// The seed value is owner-specific wiring: ModifyTeamSettings passes 5,
	// ModifyUpperUnitSettings passes 14. FlowMetricsConfigurationComponent's own test
	// only proves it seeds with whatever it is handed, so the per-owner number is
	// only pinned here.
	describe("staleness opt-in", () => {
		it("seeds the revealed field with the team default of 5 on opt-in", async () => {
			mockGetTeamSettings.mockResolvedValueOnce({
				...createMockTeamSettings(),
				stalenessThresholdDays: 0,
			});

			await renderModifyTeamSettings();

			fireEvent.click(screen.getByLabelText("Set Staleness Threshold"));

			await waitFor(() =>
				expect(screen.getByLabelText("Staleness Threshold (days)")).toHaveValue(
					5,
				),
			);
		});
	});
});
