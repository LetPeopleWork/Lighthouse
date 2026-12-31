import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IDataRetrievalSchema } from "../../../models/Common/DataRetrievalSchema";
import { getDefaultTeamSchema } from "../../../models/Common/DataRetrievalSchemaDefaults";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	TEAM_LEVEL,
} from "../../../models/Mapping/UnitLevel";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import { createMockConnectionList } from "../../../tests/mockConnectionList";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import { createMockTeamSettings } from "../../../tests/TestDataProvider";
import { waitPastTheDebounce } from "../../../tests/waitPastTheDebounce";
import GeneralSettingsComponent from "./GeneralSettingsComponent";

// Opening a board picker needs a system administrator, so most tests render as one.
const rbac = vi.hoisted(() => ({ isSystemAdmin: true }));

vi.mock("../../../hooks/useRbac", () => ({
	useRbac: () => ({
		isLoading: false,
		isRbacEnabled: true,
		isSystemAdmin: rbac.isSystemAdmin,
		canCreateTeam: true,
		canCreatePortfolio: true,
		isTeamAdmin: () => true,
		isPortfolioAdmin: () => true,
		summary: {
			isRbacEnabled: true,
			isSystemAdmin: rbac.isSystemAdmin,
			canCreateTeam: true,
			canCreatePortfolio: true,
			adminTeamIds: [],
			adminPortfolioIds: [],
		},
	}),
}));

// Polyfill File.prototype.text() for tests
if (typeof File !== "undefined" && !File.prototype.text) {
	File.prototype.text = function () {
		return new Promise((resolve, reject) => {
			const reader = new FileReader();
			reader.onload = () => resolve(reader.result as string);
			reader.onerror = () =>
				reject(new Error(reader.error?.message ?? "Failed to read file"));
			reader.readAsText(this);
		});
	};
}

describe("GeneralSettingsComponent", () => {
	const mockOnSettingsChange = vi.fn();
	const mockOnWorkTrackingSystemChange = vi.fn();

	const testSettings = createMockTeamSettings();
	testSettings.name = "Test Settings";
	testSettings.dataRetrievalValue = "Test Query";

	const mockWorkTrackingSystems: IWorkTrackingSystemConnection[] = [
		{
			id: 1,
			name: "Test System 1",
			workTrackingSystem: "Jira",
			options: [],
			writeBackMappingDefinitions: [],
			authenticationMethodKey: "jira.cloud",
			workTrackingSystemGetDataRetrievalDisplayName: () => "JQL Query",
			additionalFieldDefinitions: [],
		},
		{
			id: 2,
			name: "Test System 2",
			workTrackingSystem: "AzureDevOps",
			options: [],
			writeBackMappingDefinitions: [],
			authenticationMethodKey: "ado.pat",
			workTrackingSystemGetDataRetrievalDisplayName: () => "WIQL Query",
			additionalFieldDefinitions: [],
		},
	];

	beforeEach(() => {
		rbac.isSystemAdmin = true;
		mockOnSettingsChange.mockClear();
		mockOnWorkTrackingSystemChange.mockClear();
	});

	it("renders correctly with provided settings", () => {
		render(
			<GeneralSettingsComponent
				level={TEAM_LEVEL}
				settings={testSettings}
				onSettingsChange={mockOnSettingsChange}
				workTrackingSystems={mockWorkTrackingSystems}
				selectedWorkTrackingSystem={mockWorkTrackingSystems[0]}
			/>,
		);

		expect(screen.getByLabelText("Name")).toHaveValue("Test Settings");
		expect(screen.getByLabelText("JQL Query")).toHaveValue("Test Query");
		expect(
			screen.queryByText(/is not mapped on this connection/),
		).not.toBeInTheDocument();
	});

	it("calls onSettingsChange with correct arguments when name changes", () => {
		render(
			<GeneralSettingsComponent
				level={TEAM_LEVEL}
				settings={testSettings}
				onSettingsChange={mockOnSettingsChange}
			/>,
		);

		fireEvent.change(screen.getByLabelText("Name"), {
			target: { value: "Updated Settings" },
		});

		expect(mockOnSettingsChange).toHaveBeenCalledWith(
			"name",
			"Updated Settings",
		);
	});

	it("calls onSettingsChange with correct arguments when work item query changes", () => {
		render(
			<GeneralSettingsComponent
				level={TEAM_LEVEL}
				settings={{
					...testSettings,
					dataRetrievalSchema: {
						key: "jira.jql",
						displayLabel: "JQL Query",
						inputKind: "freetext",
						isRequired: true,
						isWorkItemTypesRequired: true,
						wizardHint: null,
					},
				}}
				workTrackingSystems={mockWorkTrackingSystems}
				selectedWorkTrackingSystem={mockWorkTrackingSystems[0]}
				onSettingsChange={mockOnSettingsChange}
			/>,
		);

		fireEvent.change(screen.getByLabelText("JQL Query"), {
			target: { value: "Updated Query" },
		});
		fireEvent.blur(screen.getByLabelText("JQL Query"));

		expect(mockOnSettingsChange).toHaveBeenCalledWith(
			"dataRetrievalValue",
			"Updated Query",
		);
	});

	it("renders with custom title when provided", () => {
		render(
			<GeneralSettingsComponent
				level={TEAM_LEVEL}
				settings={testSettings}
				onSettingsChange={mockOnSettingsChange}
				title="Custom Title"
			/>,
		);

		expect(screen.getByText("Custom Title")).toBeInTheDocument();
	});

	it("handles null settings gracefully", () => {
		render(
			<GeneralSettingsComponent
				level={TEAM_LEVEL}
				settings={null}
				onSettingsChange={mockOnSettingsChange}
			/>,
		);

		expect(screen.getByLabelText("Name")).toHaveValue("");
	});

	it("shows work tracking system selection when showWorkTrackingSystemSelection is true", () => {
		const mockTerminologyService = createMockTerminologyService();
		mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
			{ key: "WORK_TRACKING_SYSTEM", value: "System" },
			{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
		]);

		const mockApiContext = createMockApiServiceContext({
			connectionsApi: createMockConnectionList(),
			terminologyService: mockTerminologyService,
		});

		const queryClient = new QueryClient({
			defaultOptions: {
				queries: {
					retry: false,
				},
			},
		});

		render(
			<QueryClientProvider client={queryClient}>
				<ApiServiceContext.Provider value={mockApiContext}>
					<TerminologyProvider>
						<GeneralSettingsComponent
							level={TEAM_LEVEL}
							settings={testSettings}
							onSettingsChange={mockOnSettingsChange}
							workTrackingSystems={mockWorkTrackingSystems}
							selectedWorkTrackingSystem={mockWorkTrackingSystems[0]}
							onWorkTrackingSystemChange={mockOnWorkTrackingSystemChange}
							showWorkTrackingSystemSelection={true}
						/>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</QueryClientProvider>,
		);

		expect(screen.getByRole("combobox")).toBeInTheDocument();
	});

	it("calls onWorkTrackingSystemChange when switching work tracking systems", async () => {
		const mockConnectionList = createMockConnectionList();

		const mockTerminologyService = createMockTerminologyService();
		mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
			{ key: "WORK_TRACKING_SYSTEM", value: "System" },
			{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
		]);

		const mockApiContext = createMockApiServiceContext({
			connectionsApi: mockConnectionList,
			terminologyService: mockTerminologyService,
		});

		const queryClient = new QueryClient({
			defaultOptions: {
				queries: {
					retry: false,
				},
			},
		});

		render(
			<QueryClientProvider client={queryClient}>
				<ApiServiceContext.Provider value={mockApiContext}>
					<TerminologyProvider>
						<GeneralSettingsComponent
							level={TEAM_LEVEL}
							settings={testSettings}
							onSettingsChange={mockOnSettingsChange}
							workTrackingSystems={mockWorkTrackingSystems}
							selectedWorkTrackingSystem={mockWorkTrackingSystems[0]}
							onWorkTrackingSystemChange={mockOnWorkTrackingSystemChange}
							showWorkTrackingSystemSelection={true}
						/>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</QueryClientProvider>,
		);

		const selectElement = screen.getByRole("combobox");

		await userEvent.click(selectElement);
		await waitFor(() => {
			expect(screen.getByText("Test System 2")).toBeInTheDocument();
		});
		await userEvent.click(screen.getByText("Test System 2"));

		expect(mockOnWorkTrackingSystemChange).toHaveBeenCalled();
	});

	it("preserves dataRetrievalValue when no previous system was selected", async () => {
		const mockConnectionList = createMockConnectionList();

		const mockTerminologyService = createMockTerminologyService();
		mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
			{ key: "WORK_TRACKING_SYSTEM", value: "System" },
			{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
		]);

		const mockApiContext = createMockApiServiceContext({
			connectionsApi: mockConnectionList,
			terminologyService: mockTerminologyService,
		});

		const queryClient = new QueryClient({
			defaultOptions: {
				queries: {
					retry: false,
				},
			},
		});

		render(
			<QueryClientProvider client={queryClient}>
				<ApiServiceContext.Provider value={mockApiContext}>
					<TerminologyProvider>
						<GeneralSettingsComponent
							level={TEAM_LEVEL}
							settings={testSettings}
							onSettingsChange={mockOnSettingsChange}
							workTrackingSystems={mockWorkTrackingSystems}
							selectedWorkTrackingSystem={null} // No previous system
							onWorkTrackingSystemChange={mockOnWorkTrackingSystemChange}
							showWorkTrackingSystemSelection={true}
						/>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</QueryClientProvider>,
		);

		const selectElement = screen.getByRole("combobox");

		await userEvent.click(selectElement);
		await waitFor(() => {
			expect(screen.getByText("Test System 1")).toBeInTheDocument();
		});
		await userEvent.click(screen.getByText("Test System 1")); // Select first system when none was selected

		expect(mockOnWorkTrackingSystemChange).toHaveBeenCalled();
		// Should NOT clear dataRetrievalValue when no previous system was selected
		expect(mockOnSettingsChange).not.toHaveBeenCalledWith(
			"dataRetrievalValue",
			"",
		);
	});

	it("shows wizard button when selected work tracking system is CSV", () => {
		const mockTerminologyService = createMockTerminologyService();
		mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
			{ key: "WORK_TRACKING_SYSTEM", value: "System" },
			{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
		]);

		const mockApiContext = createMockApiServiceContext({
			connectionsApi: createMockConnectionList(),
			terminologyService: mockTerminologyService,
		});

		const queryClient = new QueryClient({
			defaultOptions: {
				queries: {
					retry: false,
				},
			},
		});

		const csvSystem: IWorkTrackingSystemConnection = {
			id: 3,
			name: "CSV System",
			workTrackingSystem: "Csv",
			options: [],
			writeBackMappingDefinitions: [],
			authenticationMethodKey: "none",
			workTrackingSystemGetDataRetrievalDisplayName: () => "CSV File Content",
			additionalFieldDefinitions: [],
		};

		render(
			<QueryClientProvider client={queryClient}>
				<ApiServiceContext.Provider value={mockApiContext}>
					<TerminologyProvider>
						<GeneralSettingsComponent
							level={TEAM_LEVEL}
							settings={testSettings}
							onSettingsChange={mockOnSettingsChange}
							workTrackingSystems={[...mockWorkTrackingSystems, csvSystem]}
							selectedWorkTrackingSystem={csvSystem}
							onWorkTrackingSystemChange={mockOnWorkTrackingSystemChange}
							showWorkTrackingSystemSelection={true}
						/>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</QueryClientProvider>,
		);

		// Should show wizard button for CSV upload
		expect(
			screen.getByRole("button", { name: /Select CSV File/i }),
		).toBeInTheDocument();
	});

	it("handles missing onWorkTrackingSystemChange callback gracefully", () => {
		const mockTerminologyService = createMockTerminologyService();
		mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
			{ key: "WORK_TRACKING_SYSTEM", value: "System" },
			{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
		]);

		const mockApiContext = createMockApiServiceContext({
			connectionsApi: createMockConnectionList(),
			terminologyService: mockTerminologyService,
		});

		const queryClient = new QueryClient({
			defaultOptions: {
				queries: {
					retry: false,
				},
			},
		});

		// Test without onWorkTrackingSystemChange callback
		expect(() => {
			render(
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider value={mockApiContext}>
						<TerminologyProvider>
							<GeneralSettingsComponent
								level={TEAM_LEVEL}
								settings={testSettings}
								onSettingsChange={mockOnSettingsChange}
								workTrackingSystems={mockWorkTrackingSystems}
								selectedWorkTrackingSystem={mockWorkTrackingSystems[0]}
								showWorkTrackingSystemSelection={true}
								// onWorkTrackingSystemChange is intentionally omitted
							/>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</QueryClientProvider>,
			);
		}).not.toThrow();

		expect(screen.getByRole("combobox")).toBeInTheDocument();
	});

	describe("Wizard Functionality", () => {
		it("opens wizard button when CSV system is selected", async () => {
			const mockConnectionList = createMockConnectionList();

			const mockTerminologyService = createMockTerminologyService();
			mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
				{ key: "WORK_TRACKING_SYSTEM", value: "System" },
				{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
			]);

			const mockApiContext = createMockApiServiceContext({
				connectionsApi: mockConnectionList,
				terminologyService: mockTerminologyService,
			});

			const queryClient = new QueryClient({
				defaultOptions: {
					queries: {
						retry: false,
					},
				},
			});

			const csvSystem: IWorkTrackingSystemConnection = {
				id: 3,
				name: "CSV System",
				workTrackingSystem: "Csv",
				options: [],
				writeBackMappingDefinitions: [],
				authenticationMethodKey: "none",
				workTrackingSystemGetDataRetrievalDisplayName: () => "CSV File Content",
				additionalFieldDefinitions: [],
			};

			render(
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider value={mockApiContext}>
						<TerminologyProvider>
							<GeneralSettingsComponent
								level={TEAM_LEVEL}
								settings={testSettings}
								onSettingsChange={mockOnSettingsChange}
								workTrackingSystems={[csvSystem]}
								selectedWorkTrackingSystem={csvSystem}
								onWorkTrackingSystemChange={mockOnWorkTrackingSystemChange}
								showWorkTrackingSystemSelection={true}
							/>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</QueryClientProvider>,
			);

			// The wizard button should be present for CSV system
			const wizardButton = await screen.findByRole("button", {
				name: /Select CSV File/i,
			});
			expect(wizardButton).toBeInTheDocument();
		});

		it("wizard button is clickable and interactive", async () => {
			const mockConnectionList = createMockConnectionList();

			const mockTerminologyService = createMockTerminologyService();
			mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
				{ key: "WORK_TRACKING_SYSTEM", value: "System" },
				{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
			]);

			const mockApiContext = createMockApiServiceContext({
				connectionsApi: mockConnectionList,
				terminologyService: mockTerminologyService,
			});

			const queryClient = new QueryClient({
				defaultOptions: {
					queries: {
						retry: false,
					},
				},
			});

			const csvSystem: IWorkTrackingSystemConnection = {
				id: 3,
				name: "CSV System",
				workTrackingSystem: "Csv",
				options: [],
				writeBackMappingDefinitions: [],
				authenticationMethodKey: "none",
				workTrackingSystemGetDataRetrievalDisplayName: () => "CSV File Content",
				additionalFieldDefinitions: [],
			};

			render(
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider value={mockApiContext}>
						<TerminologyProvider>
							<GeneralSettingsComponent
								level={TEAM_LEVEL}
								settings={testSettings}
								onSettingsChange={mockOnSettingsChange}
								workTrackingSystems={[csvSystem]}
								selectedWorkTrackingSystem={csvSystem}
								onWorkTrackingSystemChange={mockOnWorkTrackingSystemChange}
								showWorkTrackingSystemSelection={true}
							/>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</QueryClientProvider>,
			);

			const wizardButton = await screen.findByRole("button", {
				name: /Select CSV File/i,
			});

			// Click the wizard button
			await userEvent.click(wizardButton);

			// After clicking, the wizard button should still be visible (until wizard completes)
			expect(wizardButton).toBeInTheDocument();
		});

		it("does not show wizard buttons when selected system has no wizards", () => {
			const mockConnectionList = createMockConnectionList();

			const mockTerminologyService = createMockTerminologyService();
			mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
				{ key: "WORK_TRACKING_SYSTEM", value: "System" },
				{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
			]);

			const mockApiContext = createMockApiServiceContext({
				connectionsApi: mockConnectionList,
				terminologyService: mockTerminologyService,
			});

			const queryClient = new QueryClient({
				defaultOptions: {
					queries: {
						retry: false,
					},
				},
			});

			// Jira system has no registered wizards
			render(
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider value={mockApiContext}>
						<TerminologyProvider>
							<GeneralSettingsComponent
								level={TEAM_LEVEL}
								settings={testSettings}
								onSettingsChange={mockOnSettingsChange}
								workTrackingSystems={mockWorkTrackingSystems}
								selectedWorkTrackingSystem={mockWorkTrackingSystems[0]} // Jira
								onWorkTrackingSystemChange={mockOnWorkTrackingSystemChange}
								showWorkTrackingSystemSelection={true}
							/>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</QueryClientProvider>,
			);

			// Should not show any wizard buttons
			expect(
				screen.queryByRole("button", { name: /Upload/i }),
			).not.toBeInTheDocument();
		});

		it("does not show wizard buttons when no work tracking system is selected", () => {
			const mockConnectionList = createMockConnectionList();

			const mockTerminologyService = createMockTerminologyService();
			mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
				{ key: "WORK_TRACKING_SYSTEM", value: "System" },
				{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
			]);

			const mockApiContext = createMockApiServiceContext({
				connectionsApi: mockConnectionList,
				terminologyService: mockTerminologyService,
			});

			const queryClient = new QueryClient({
				defaultOptions: {
					queries: {
						retry: false,
					},
				},
			});

			render(
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider value={mockApiContext}>
						<TerminologyProvider>
							<GeneralSettingsComponent
								level={TEAM_LEVEL}
								settings={testSettings}
								onSettingsChange={mockOnSettingsChange}
								workTrackingSystems={mockWorkTrackingSystems}
								selectedWorkTrackingSystem={null} // No system selected
								onWorkTrackingSystemChange={mockOnWorkTrackingSystemChange}
								showWorkTrackingSystemSelection={true}
							/>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</QueryClientProvider>,
			);

			// Should not show any wizard buttons
			expect(
				screen.queryByRole("button", { name: /Upload/i }),
			).not.toBeInTheDocument();
		});

		it("shows wizard buttons based on selected system regardless of showWorkTrackingSystemSelection", () => {
			// This test verifies that wizard buttons are controlled by whether a system
			// is selected, not by the showWorkTrackingSystemSelection flag.
			// This allows wizards to be used even when the selection UI is hidden.
			const mockConnectionList = createMockConnectionList();

			const mockTerminologyService = createMockTerminologyService();
			mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
				{ key: "WORK_TRACKING_SYSTEM", value: "System" },
				{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
			]);

			const mockApiContext = createMockApiServiceContext({
				connectionsApi: mockConnectionList,
				terminologyService: mockTerminologyService,
			});

			const queryClient = new QueryClient({
				defaultOptions: {
					queries: {
						retry: false,
					},
				},
			});

			const csvSystem: IWorkTrackingSystemConnection = {
				id: 3,
				name: "CSV System",
				workTrackingSystem: "Csv",
				options: [],
				writeBackMappingDefinitions: [],
				authenticationMethodKey: "none",
				workTrackingSystemGetDataRetrievalDisplayName: () => "CSV File Content",
				additionalFieldDefinitions: [],
			};

			render(
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider value={mockApiContext}>
						<TerminologyProvider>
							<GeneralSettingsComponent
								level={TEAM_LEVEL}
								settings={testSettings}
								onSettingsChange={mockOnSettingsChange}
								workTrackingSystems={[csvSystem]}
								selectedWorkTrackingSystem={csvSystem}
								onWorkTrackingSystemChange={mockOnWorkTrackingSystemChange}
								showWorkTrackingSystemSelection={false} // Disabled
							/>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</QueryClientProvider>,
			);

			// Wizard buttons appear if a system with wizards is selected,
			// even when the selection dropdown UI is hidden
			expect(
				screen.getByRole("button", { name: /Select CSV File/i }),
			).toBeInTheDocument();
		});

		it("shows multiple wizard buttons when system has multiple wizards", async () => {
			// This is a future-proofing test for when systems have multiple wizards
			// Currently only CSV has one wizard, but this validates the rendering logic
			const mockConnectionList = createMockConnectionList();

			const mockTerminologyService = createMockTerminologyService();
			mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
				{ key: "WORK_TRACKING_SYSTEM", value: "System" },
				{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
			]);

			const mockApiContext = createMockApiServiceContext({
				connectionsApi: mockConnectionList,
				terminologyService: mockTerminologyService,
			});

			const queryClient = new QueryClient({
				defaultOptions: {
					queries: {
						retry: false,
					},
				},
			});

			const csvSystem: IWorkTrackingSystemConnection = {
				id: 3,
				name: "CSV System",
				workTrackingSystem: "Csv",
				options: [],
				writeBackMappingDefinitions: [],
				authenticationMethodKey: "none",
				workTrackingSystemGetDataRetrievalDisplayName: () => "CSV File Content",
				additionalFieldDefinitions: [],
			};

			render(
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider value={mockApiContext}>
						<TerminologyProvider>
							<GeneralSettingsComponent
								level={TEAM_LEVEL}
								settings={testSettings}
								onSettingsChange={mockOnSettingsChange}
								workTrackingSystems={[csvSystem]}
								selectedWorkTrackingSystem={csvSystem}
								onWorkTrackingSystemChange={mockOnWorkTrackingSystemChange}
								showWorkTrackingSystemSelection={true}
							/>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</QueryClientProvider>,
			);

			// For CSV, we expect 1 wizard button
			const wizardButtons = await screen.findAllByRole("button", {
				name: /Select/i,
			});

			// Should have at least one wizard button for CSV
			expect(wizardButtons.length).toBeGreaterThanOrEqual(1);
		});
	});

	describe("handleWizardComplete integration", () => {
		it("updates all fields when CSV wizard completes with populated data", async () => {
			const mockConnectionList = createMockConnectionList();

			const mockTerminologyService = createMockTerminologyService();
			mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
				{ key: "WORK_TRACKING_SYSTEM", value: "System" },
				{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
			]);

			const mockApiContext = createMockApiServiceContext({
				connectionsApi: mockConnectionList,
				terminologyService: mockTerminologyService,
			});

			const queryClient = new QueryClient({
				defaultOptions: {
					queries: {
						retry: false,
					},
				},
			});

			const csvSystem: IWorkTrackingSystemConnection = {
				id: 3,
				name: "CSV System",
				workTrackingSystem: "Csv",
				options: [],
				writeBackMappingDefinitions: [],
				authenticationMethodKey: "none",
				workTrackingSystemGetDataRetrievalDisplayName: () => "CSV File Content",
				additionalFieldDefinitions: [],
			};

			// Start with settings that have existing values
			const settingsWithData = createMockTeamSettings();
			settingsWithData.name = "Test Settings";
			settingsWithData.dataRetrievalValue = "Existing Query";
			settingsWithData.workItemTypes = ["OldType"];
			settingsWithData.toDoStates = ["Old To Do"];
			settingsWithData.doingStates = ["Old In Progress"];
			settingsWithData.doneStates = ["Old Done"];

			render(
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider value={mockApiContext}>
						<TerminologyProvider>
							<GeneralSettingsComponent
								level={TEAM_LEVEL}
								settings={settingsWithData}
								onSettingsChange={mockOnSettingsChange}
								workTrackingSystems={[csvSystem]}
								selectedWorkTrackingSystem={csvSystem}
								showWorkTrackingSystemSelection={false}
							/>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</QueryClientProvider>,
			);

			// Open the wizard
			const uploadButton = screen.getByRole("button", {
				name: /Select CSV File/i,
			});
			await userEvent.click(uploadButton);

			await waitFor(() => {
				expect(screen.getAllByText(/Select CSV File/i).length).toBeGreaterThan(
					0,
				);
			});

			// Upload a CSV file with work item data
			const csvContent =
				"ID,Type,Status\n1,Story,To Do\n2,Bug,In Progress\n3,Task,Done";
			const file = new File([csvContent], "test.csv", { type: "text/csv" });

			const input = screen.getByLabelText("Choose File", {
				selector: "input[type='file']",
			});

			await userEvent.upload(input, file);

			await waitFor(() => {
				expect(screen.getByText("test.csv")).toBeInTheDocument();
			});

			// Complete the wizard
			const useFileButton = screen.getByRole("button", { name: "Use File" });
			await userEvent.click(useFileButton);

			// Verify that onSettingsChange was called with the dataRetrievalValue
			// (CSV wizard only populates dataRetrievalValue, leaves other arrays empty)
			await waitFor(() => {
				expect(mockOnSettingsChange).toHaveBeenCalledWith(
					"dataRetrievalValue",
					csvContent,
				);
			});

			// Verify that empty arrays from CSV wizard don't trigger updates
			// (preserving existing workItemTypes, states, etc.)
			expect(mockOnSettingsChange).not.toHaveBeenCalledWith(
				"workItemTypes",
				expect.anything(),
			);
			expect(mockOnSettingsChange).not.toHaveBeenCalledWith(
				"toDoStates",
				expect.anything(),
			);
			expect(mockOnSettingsChange).not.toHaveBeenCalledWith(
				"doingStates",
				expect.anything(),
			);
			expect(mockOnSettingsChange).not.toHaveBeenCalledWith(
				"doneStates",
				expect.anything(),
			);
		});
	});

	describe("Schema-driven behavior", () => {
		const linearTeamSystem: IWorkTrackingSystemConnection = {
			id: 4,
			name: "Linear System",
			workTrackingSystem: "Linear",
			options: [],
			writeBackMappingDefinitions: [],
			authenticationMethodKey: "linear.apikey",
			workTrackingSystemGetDataRetrievalDisplayName: () => "Linear Team",
			additionalFieldDefinitions: [],
		};

		it("hides data retrieval field when schema inputKind is none", () => {
			const settingsWithNoneSchema = {
				...createMockTeamSettings(),
				dataRetrievalSchema: {
					key: "linear.projects",
					displayLabel: "Linear Projects",
					inputKind: "none" as const,
					isRequired: false,
					isWorkItemTypesRequired: false,
					wizardHint: null,
				},
			};

			render(
				<GeneralSettingsComponent
					level={TEAM_LEVEL}
					settings={settingsWithNoneSchema}
					onSettingsChange={mockOnSettingsChange}
					workTrackingSystems={[linearTeamSystem]}
					selectedWorkTrackingSystem={linearTeamSystem}
				/>,
			);

			expect(screen.getByLabelText("Name")).toBeInTheDocument();
			expect(
				screen.queryByLabelText("Linear Projects"),
			).not.toBeInTheDocument();
		});

		it("renders data retrieval field as read-only when schema inputKind is wizard-select", () => {
			const settingsWithWizardSchema = {
				...createMockTeamSettings(),
				dataRetrievalValue: "team-uuid-123",
				dataRetrievalSchema: {
					key: "linear.team",
					displayLabel: "Linear Team",
					inputKind: "wizard-select" as const,
					isRequired: true,
					isWorkItemTypesRequired: false,
					wizardHint: "linear-team-select",
				},
			};

			render(
				<GeneralSettingsComponent
					level={TEAM_LEVEL}
					settings={settingsWithWizardSchema}
					onSettingsChange={mockOnSettingsChange}
					workTrackingSystems={[linearTeamSystem]}
					selectedWorkTrackingSystem={linearTeamSystem}
				/>,
			);

			const textField = screen.getByLabelText("Linear Team");
			expect(textField).toBeInTheDocument();
			expect(textField).toHaveValue("team-uuid-123");
			expect(textField).toHaveAttribute("readonly");
		});

		it("uses schema displayLabel for the data retrieval field label", () => {
			const settingsWithSchema = {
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

			render(
				<GeneralSettingsComponent
					level={TEAM_LEVEL}
					settings={settingsWithSchema}
					onSettingsChange={mockOnSettingsChange}
					workTrackingSystems={[linearTeamSystem]}
					selectedWorkTrackingSystem={linearTeamSystem}
				/>,
			);

			expect(screen.getByLabelText("Linear Team")).toBeInTheDocument();
		});

		it("falls back to connection display name when schema has no displayLabel", () => {
			const settingsWithoutSchema = createMockTeamSettings();

			render(
				<GeneralSettingsComponent
					level={TEAM_LEVEL}
					settings={settingsWithoutSchema}
					onSettingsChange={mockOnSettingsChange}
					workTrackingSystems={[linearTeamSystem]}
					selectedWorkTrackingSystem={linearTeamSystem}
				/>,
			);

			expect(screen.getByLabelText("Linear Team")).toBeInTheDocument();
		});
	});

	// The guidance rides on the schema, so one shared field renders it for whichever connector has
	// something to say. This covers the edit pages only; the create wizard renders its own field.
	describe("telling a flow coach what the query field wants", () => {
		const WORKED_EXAMPLE = "active=true^priority=1";

		const GUIDANCE =
			"To get an encoded query, filter a list in ServiceNow, right-click the filter breadcrumb, and choose Copy query";

		const serviceNowSystem: IWorkTrackingSystemConnection = {
			id: 5,
			name: "Acme ServiceNow",
			workTrackingSystem: "ServiceNow",
			options: [],
			writeBackMappingDefinitions: [],
			authenticationMethodKey: "servicenow.basic",
			workTrackingSystemGetDataRetrievalDisplayName: () => "ServiceNow Query",
			additionalFieldDefinitions: [],
		};

		const aServiceNowTeam = () => ({
			...createMockTeamSettings(),
			dataRetrievalValue: "",
			dataRetrievalSchema: {
				key: "servicenow.query",
				displayLabel: "ServiceNow Query (Encoded Query)",
				inputKind: "freetext",
				isRequired: true,
				isWorkItemTypesRequired: true,
				wizardHint: null,
				placeholder: WORKED_EXAMPLE,
				helpText: GUIDANCE,
			} as unknown as IDataRetrievalSchema,
		});

		it("shows a worked example in the empty field and the guidance beneath it", () => {
			render(
				<GeneralSettingsComponent
					level={TEAM_LEVEL}
					settings={aServiceNowTeam()}
					onSettingsChange={mockOnSettingsChange}
					workTrackingSystems={[serviceNowSystem]}
					selectedWorkTrackingSystem={serviceNowSystem}
				/>,
			);

			expect(
				screen.getByLabelText("ServiceNow Query (Encoded Query)"),
			).toHaveAttribute("placeholder", WORKED_EXAMPLE);
			expect(screen.getByText(GUIDANCE)).toBeInTheDocument();
		});

		// No layout shift and no empty helper row for a connector that has nothing to explain.
		it("leaves a connector with nothing to explain exactly as it was", () => {
			const { container } = render(
				<GeneralSettingsComponent
					level={TEAM_LEVEL}
					settings={testSettings}
					onSettingsChange={mockOnSettingsChange}
					workTrackingSystems={mockWorkTrackingSystems}
					selectedWorkTrackingSystem={mockWorkTrackingSystems[0]}
				/>,
			);

			expect(screen.getByLabelText("JQL Query")).not.toHaveAttribute(
				"placeholder",
			);
			expect(container.querySelector(".MuiFormHelperText-root")).toBeNull();
		});
	});

	// Opening a picker is a system-administrator action. Offering it to anyone else ends in a 403
	// shown as "Failed to load boards. Please try again."
	describe("who is offered a board picker", () => {
		beforeEach(() => {
			rbac.isSystemAdmin = true;
		});

		it.each([
			["Linear", "Select Linear Team", "Team", false],
			["Jira", "Select Jira Board", "Board", true],
		] as const)(
			"for %s, %s opens a picker that says %s, and item types are shown: %s",
			async (tracker, entry, noun, showsItemTypes) => {
				const connectionsApi = createMockConnectionsApi();
				connectionsApi.getBoards = vi
					.fn()
					.mockResolvedValue([{ id: "1", name: "Rockets" }]);
				connectionsApi.getBoard = vi.fn().mockResolvedValue({
					dataRetrievalValue: "Rockets",
					workItemTypes: showsItemTypes ? ["Bug"] : [],
					toDoStates: ["Backlog"],
					doingStates: [],
					doneStates: [],
				});
				render(
					<ApiServiceContext.Provider
						value={createMockApiServiceContext({ connectionsApi })}
					>
						<GeneralSettingsComponent
							settings={{
								...testSettings,
								dataRetrievalSchema: getDefaultTeamSchema({
									workTrackingSystem: tracker,
								}),
							}}
							onSettingsChange={mockOnSettingsChange}
							workTrackingSystems={mockWorkTrackingSystems}
							selectedWorkTrackingSystem={{
								...mockWorkTrackingSystems[0],
								workTrackingSystem: tracker,
							}}
							level={TEAM_LEVEL}
						/>
					</ApiServiceContext.Provider>,
				);

				await userEvent.click(screen.getByRole("button", { name: entry }));

				expect(
					screen.getByRole("dialog", { name: `Select ${noun}` }),
				).toBeInTheDocument();
				await userEvent.click(await screen.findByLabelText(noun));
				await userEvent.click(screen.getByRole("option", { name: "Rockets" }));
				expect(await screen.findByText("Backlog")).toBeInTheDocument();
				expect(screen.queryAllByText("Work Item Types")).toHaveLength(
					showsItemTypes ? 1 : 0,
				);
			},
		);

		it("offers it to a system administrator", () => {
			render(
				<GeneralSettingsComponent
					settings={testSettings}
					onSettingsChange={mockOnSettingsChange}
					workTrackingSystems={mockWorkTrackingSystems}
					selectedWorkTrackingSystem={mockWorkTrackingSystems[0]}
					level={TEAM_LEVEL}
				/>,
			);

			expect(
				screen.getByRole("button", { name: "Select Jira Board" }),
			).toBeInTheDocument();
		});

		it.each([
			[TEAM_LEVEL, true],
			[LEVEL_ABOVE_THE_LEAF_UNITS, false],
		])(
			"offers the Linear team picker on level %s only if that level holds Teams: %s",
			(level, offered) => {
				render(
					<GeneralSettingsComponent
						settings={testSettings}
						onSettingsChange={mockOnSettingsChange}
						workTrackingSystems={mockWorkTrackingSystems}
						selectedWorkTrackingSystem={{
							...mockWorkTrackingSystems[0],
							workTrackingSystem: "Linear",
						}}
						level={level}
					/>,
				);

				expect(
					screen.queryByRole("button", { name: "Select Linear Team" }) !== null,
				).toBe(offered);
			},
		);

		it("does not offer it to someone who cannot open it", () => {
			rbac.isSystemAdmin = false;

			render(
				<GeneralSettingsComponent
					settings={testSettings}
					onSettingsChange={mockOnSettingsChange}
					workTrackingSystems={mockWorkTrackingSystems}
					selectedWorkTrackingSystem={mockWorkTrackingSystems[0]}
					level={TEAM_LEVEL}
				/>,
			);

			expect(
				screen.queryByRole("button", { name: "Select Jira Board" }),
			).not.toBeInTheDocument();
		});
	});

	describe("a Jira connection whose sign-in Jira offers no boards to", () => {
		const NO_BOARDS_FOR_THIS_SIGN_IN =
			"Jira does not offer boards to scoped API tokens or Jira Cloud (OAuth). Enter the query by hand.";

		const aJiraConnectionSigningInWith = (
			authenticationMethodKey: string,
		): IWorkTrackingSystemConnection => ({
			...mockWorkTrackingSystems[0],
			authenticationMethodKey,
		});

		const renderTheSettingsOf = (
			authenticationMethodKey: string,
			level: number,
		) => {
			const getBoards = vi.fn().mockResolvedValue([]);

			render(
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({
						connectionsApi: { ...createMockConnectionsApi(), getBoards },
					})}
				>
					<GeneralSettingsComponent
						settings={testSettings}
						onSettingsChange={mockOnSettingsChange}
						workTrackingSystems={mockWorkTrackingSystems}
						selectedWorkTrackingSystem={aJiraConnectionSigningInWith(
							authenticationMethodKey,
						)}
						level={level}
					/>
				</ApiServiceContext.Provider>,
			);

			return getBoards;
		};

		beforeEach(() => {
			rbac.isSystemAdmin = true;
		});

		it.each([
			["jira.scopedtoken", TEAM_LEVEL],
			["jira.scopedtoken", LEVEL_ABOVE_THE_LEAF_UNITS],
			["jira.oauth", TEAM_LEVEL],
			["jira.oauth", LEVEL_ABOVE_THE_LEAF_UNITS],
		] as const)(
			"shows the picker disabled and says why for %s on level %s settings",
			async (authenticationMethodKey, level) => {
				const user = userEvent.setup();
				const getBoards = renderTheSettingsOf(authenticationMethodKey, level);

				const picker = screen.getByRole("button", {
					name: "Select Jira Board",
				});
				expect(picker).toBeDisabled();

				await user.hover(picker.parentElement ?? picker);
				expect((await screen.findByRole("tooltip")).textContent).toBe(
					NO_BOARDS_FOR_THIS_SIGN_IN,
				);

				await userEvent.click(picker, { pointerEventsCheck: 0 });
				expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
				expect(getBoards).not.toHaveBeenCalled();
			},
		);

		it.each(["jira.cloud", "jira.datacenter"])(
			"leaves the picker usable for %s",
			async (authenticationMethodKey) => {
				const getBoards = renderTheSettingsOf(
					authenticationMethodKey,
					TEAM_LEVEL,
				);

				await userEvent.click(
					screen.getByRole("button", { name: "Select Jira Board" }),
				);

				await waitFor(() => expect(getBoards).toHaveBeenCalledOnce());
			},
		);
	});

	describe("the query is committed when the field is left", () => {
		const aTeamWithAFreetextQuery = () => ({
			...createMockTeamSettings(),
			dataRetrievalValue: "project = LH",
			dataRetrievalSchema: {
				key: "jira.jql",
				displayLabel: "JQL Query",
				inputKind: "freetext",
				isRequired: true,
				isWorkItemTypesRequired: true,
				wizardHint: null,
			} as IDataRetrievalSchema,
		});

		const queryChanges = () =>
			mockOnSettingsChange.mock.calls.filter(
				([key]) => key === "dataRetrievalValue",
			);

		const renderQueryField = (settings = aTeamWithAFreetextQuery()) =>
			render(
				<GeneralSettingsComponent
					level={TEAM_LEVEL}
					settings={settings}
					onSettingsChange={mockOnSettingsChange}
					workTrackingSystems={mockWorkTrackingSystems}
					selectedWorkTrackingSystem={mockWorkTrackingSystems[0]}
				/>,
			);

		it("hands over no change while the query is being typed", async () => {
			const user = userEvent.setup();
			renderQueryField();

			const query = screen.getByLabelText("JQL Query");
			await user.click(query);
			await user.type(query, " AND team = Red");
			await waitPastTheDebounce();

			expect(queryChanges()).toHaveLength(0);
			expect(query).toHaveValue("project = LH AND team = Red");
		});

		it("hands over the edited query once, when the field is left", async () => {
			const user = userEvent.setup();
			renderQueryField();

			const query = screen.getByLabelText("JQL Query");
			await user.click(query);
			await user.type(query, " AND team = Red");
			await user.tab();

			expect(queryChanges()).toEqual([
				["dataRetrievalValue", "project = LH AND team = Red"],
			]);
		});

		it("hands over nothing when the query is edited back to what it was", async () => {
			const user = userEvent.setup();
			renderQueryField();

			const query = screen.getByLabelText("JQL Query");
			await user.click(query);
			await user.type(query, "x");
			await user.keyboard("{Backspace}");
			await user.tab();

			expect(queryChanges()).toHaveLength(0);
		});

		it("hands over nothing when the query is focused and left without an edit", async () => {
			const user = userEvent.setup();
			renderQueryField();

			await user.click(screen.getByLabelText("JQL Query"));
			await user.tab();

			expect(queryChanges()).toHaveLength(0);
		});

		it("hands over a changed name at once, without waiting for the field to be left", async () => {
			const user = userEvent.setup();
			renderQueryField();

			await user.type(screen.getByLabelText("Name"), "Z");

			expect(mockOnSettingsChange).toHaveBeenCalledWith("name", "Team AZ");
		});

		it("hands over nothing from a read-only query that is focused and left", () => {
			renderQueryField({
				...aTeamWithAFreetextQuery(),
				dataRetrievalValue: "team-uuid-123",
				dataRetrievalSchema: {
					key: "linear.team",
					displayLabel: "JQL Query",
					inputKind: "wizard-select" as const,
					isRequired: true,
					isWorkItemTypesRequired: false,
					wizardHint: "linear-team-select",
				},
			});

			// A user cannot type into a read-only field, so the change is forced past it.
			const query = screen.getByLabelText("JQL Query");
			fireEvent.focus(query);
			fireEvent.change(query, { target: { value: "team-uuid-456" } });
			fireEvent.blur(query);

			expect(queryChanges()).toHaveLength(0);
		});

		it("shows a query that arrives from outside in place of what was being typed", async () => {
			const user = userEvent.setup();
			const view = renderQueryField();

			const query = screen.getByLabelText("JQL Query");
			await user.click(query);
			await user.type(query, " AND team = Red");

			view.rerender(
				<GeneralSettingsComponent
					level={TEAM_LEVEL}
					settings={{
						...aTeamWithAFreetextQuery(),
						dataRetrievalValue: "project = OTHER",
					}}
					onSettingsChange={mockOnSettingsChange}
					workTrackingSystems={mockWorkTrackingSystems}
					selectedWorkTrackingSystem={mockWorkTrackingSystems[0]}
				/>,
			);

			expect(screen.getByLabelText("JQL Query")).toHaveValue("project = OTHER");
		});

		it("hands over a query written by the board wizard at once, without the field being focused or left", async () => {
			rbac.isSystemAdmin = true;
			const mockTerminologyService = createMockTerminologyService();
			mockTerminologyService.getAllTerminology = vi.fn().mockResolvedValue([
				{ key: "WORK_TRACKING_SYSTEM", value: "System" },
				{ key: "WORK_TRACKING_SYSTEMS", value: "Systems" },
			]);
			const csvSystem: IWorkTrackingSystemConnection = {
				id: 3,
				name: "CSV System",
				workTrackingSystem: "Csv",
				options: [],
				writeBackMappingDefinitions: [],
				authenticationMethodKey: "none",
				workTrackingSystemGetDataRetrievalDisplayName: () => "CSV File Content",
				additionalFieldDefinitions: [],
			};
			const queryClient = new QueryClient({
				defaultOptions: { queries: { retry: false } },
			});

			render(
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider
						value={createMockApiServiceContext({
							terminologyService: mockTerminologyService,
						})}
					>
						<TerminologyProvider>
							<GeneralSettingsComponent
								level={TEAM_LEVEL}
								settings={aTeamWithAFreetextQuery()}
								onSettingsChange={mockOnSettingsChange}
								workTrackingSystems={[csvSystem]}
								selectedWorkTrackingSystem={csvSystem}
							/>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</QueryClientProvider>,
			);

			await userEvent.click(
				screen.getByRole("button", { name: /^Select CSV File/i }),
			);
			const csvContent = "ID,Type,Status\n1,Story,To Do";
			await userEvent.upload(
				screen.getByLabelText("Choose File", {
					selector: "input[type='file']",
				}),
				new File([csvContent], "board.csv", { type: "text/csv" }),
			);
			await userEvent.click(
				await screen.findByRole("button", { name: "Use File" }),
			);

			await waitFor(() =>
				expect(mockOnSettingsChange).toHaveBeenCalledWith(
					"dataRetrievalValue",
					csvContent,
				),
			);
		});
	});
});
