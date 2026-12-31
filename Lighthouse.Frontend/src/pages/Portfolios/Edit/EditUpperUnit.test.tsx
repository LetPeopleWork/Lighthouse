import { fireEvent, screen, waitFor } from "@testing-library/react";
import type React from "react";
import { BrowserRouter } from "react-router";
import type { MockedFunction } from "vitest";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import type { IPortfolioSettings } from "../../../models/Portfolio/PortfolioSettings";
import {
	ApiServiceContext,
	type IApiServiceContext,
} from "../../../services/Api/ApiServiceContext";
import { connectionsApiOver } from "../../../tests/connectionsApiOver";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import { createMockProjectSettings } from "../../../tests/TestDataProvider";
import EditUpperUnit from "./EditUpperUnit";

// Mock the router navigation
const mockNavigate = vi.fn();
let mockParams: { id?: string; level?: string } = {
	id: undefined,
	level: "2",
};
vi.mock("react-router", async () => {
	const actual = await vi.importActual("react-router");
	return {
		...actual,
		useNavigate: () => mockNavigate,
		useParams: () => mockParams,
	};
});

let mockRbacGate: { allowed: boolean; isLoading: boolean } = {
	allowed: true,
	isLoading: false,
};
vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => mockRbacGate,
}));

// The wizard is a stand-in unless a scenario asks for the real one.
const wizardShown = vi.hoisted(() => ({ real: false }));

vi.mock(
	"../../../components/Common/CreateWizards/CreateUpperUnitWizard",
	async () => {
		const actual = await vi.importActual<
			typeof import("../../../components/Common/CreateWizards/CreateUpperUnitWizard")
		>("../../../components/Common/CreateWizards/CreateUpperUnitWizard");
		return {
			default: (props: React.ComponentProps<typeof actual.default>) =>
				wizardShown.real ? (
					<actual.default {...props} />
				) : (
					<div data-testid="create-upper-unit-wizard">
						CreateUpperUnitWizard
					</div>
				),
		};
	},
);

const lastFormTitle = vi.hoisted(() => ({ value: "" }));

const renderedForm = vi.hoisted(() => ({
	getProjectSettings: undefined as
		| undefined
		| (() => Promise<IPortfolioSettings>),
	validateProjectSettings: undefined as
		| undefined
		| ((settings: IPortfolioSettings) => Promise<boolean>),
}));

// The edit form is a stand-in unless a scenario asks for the real one.
const formShown = vi.hoisted(() => ({ real: false }));

vi.mock(
	"../../../components/Common/ProjectSettings/ModifyUpperUnitSettings",
	async () => {
		const actual = await vi.importActual<
			typeof import("../../../components/Common/ProjectSettings/ModifyUpperUnitSettings")
		>("../../../components/Common/ProjectSettings/ModifyUpperUnitSettings");
		return {
			default: (props: React.ComponentProps<typeof actual.default>) => {
				renderedForm.getProjectSettings = props.getProjectSettings;
				renderedForm.validateProjectSettings = props.validateProjectSettings;
				lastFormTitle.value = props.title;
				return formShown.real ? (
					<actual.default {...props} />
				) : (
					<div data-testid="modify-project-settings">
						ModifyUpperUnitSettings
					</div>
				);
			},
		};
	},
);

// Mock URLSearchParams and window.location
const mockGet = vi.fn();

Object.defineProperty(globalThis, "location", {
	value: {
		search: "",
	},
	writable: true,
});

// Mock URLSearchParams constructor using class approach
class MockURLSearchParams {
	get = mockGet;
	append = vi.fn();
	delete = vi.fn();
	getAll = vi.fn();
	has = vi.fn();
	set = vi.fn();
	sort = vi.fn();
	toString = vi.fn();
	keys = vi.fn();
	values = vi.fn();
	entries = vi.fn();
	forEach = vi.fn();
	size = 0;
	[Symbol.iterator] = vi.fn();
}

globalThis.URLSearchParams =
	MockURLSearchParams as unknown as typeof URLSearchParams;

const mockLicenseRestrictions = {
	canCreatePortfolio: true,
	canUpdatePortfolioSettings: true,
	createPortfolioTooltip: "",
	updatePortfolioSettingsTooltip: "",
};

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => mockLicenseRestrictions,
}));

describe("EditUpperUnit", () => {
	let mockUnitService: {
		getUnitSettings: MockedFunction<
			(level: number, unit: number) => Promise<IPortfolioSettings>
		>;
		createUnit: MockedFunction<() => Promise<IPortfolioSettings>>;
		validateUnit: MockedFunction<
			(level: number, settings: IPortfolioSettings) => Promise<boolean>
		>;
		saveUnit: MockedFunction<() => Promise<IPortfolioSettings>>;
		refreshUnit: MockedFunction<() => Promise<void>>;
	};

	let mockSettingsService: {
		getDefaultProjectSettings: MockedFunction<
			() => Promise<IPortfolioSettings>
		>;
	};

	let mockWorkTrackingSystemService: {
		getConfiguredWorkTrackingSystems: MockedFunction<() => Promise<unknown[]>>;
	};

	let mockTeamService: {
		getTeams: MockedFunction<() => Promise<unknown[]>>;
	};

	const renderEditUpperUnitWithContext = () => {
		const mockApiServiceContext = {
			unitService: mockUnitService,
			settingsService: mockSettingsService,
			workTrackingSystemService: mockWorkTrackingSystemService,
			connectionsApi: connectionsApiOver(
				mockWorkTrackingSystemService as never,
			),
			teamService: mockTeamService,
			levelService: { getLevels: () => Promise.resolve(levels) },
		} as unknown as IApiServiceContext;

		return renderWithQueryClient(
			<BrowserRouter>
				<ApiServiceContext.Provider value={mockApiServiceContext}>
					<EditUpperUnit />
				</ApiServiceContext.Provider>
			</BrowserRouter>,
		);
	};

	const levels: ILevel[] = [
		{
			level: 1,
			ordinal: 1,
			unitSingular: "Squad",
			unitPlural: "Squads",
			itemSingular: "Story",
			itemPlural: "Stories",
		},
		{
			level: 2,
			ordinal: 2,
			unitSingular: "Initiative",
			unitPlural: "Initiatives",
			itemSingular: "Epic",
			itemPlural: "Epics",
		},
		{
			level: 3,
			ordinal: 3,
			unitSingular: "Program",
			unitPlural: "Programs",
			itemSingular: "Change",
			itemPlural: "Changes",
		},
	];

	beforeEach(() => {
		vi.clearAllMocks();
		mockGet.mockReturnValue(null);
		mockParams = { id: undefined, level: "2" };
		mockRbacGate = { allowed: true, isLoading: false };
		renderedForm.getProjectSettings = undefined;
		renderedForm.validateProjectSettings = undefined;
		formShown.real = false;
		wizardShown.real = false;
		// Reset window.location.search
		globalThis.location.search = "";

		mockUnitService = {
			getUnitSettings: vi.fn(),
			createUnit: vi.fn(),
			validateUnit: vi.fn(),
			saveUnit: vi.fn(),
			refreshUnit: vi.fn(),
		};

		mockSettingsService = {
			getDefaultProjectSettings: vi.fn(),
		};

		mockWorkTrackingSystemService = {
			getConfiguredWorkTrackingSystems: vi.fn(),
		};

		mockTeamService = {
			getTeams: vi.fn(),
		};

		// Default mock responses
		mockSettingsService.getDefaultProjectSettings.mockResolvedValue({
			id: 0,
			name: "",
			dataRetrievalValue: "",
			workItemTypes: [],
			defaultAmountOfWorkItemsPerFeature: 5,
			toDoStates: [],
			doingStates: [],
			doneStates: [],
			workTrackingSystemConnectionId: 1,
			serviceLevelExpectationProbability: 70,
			serviceLevelExpectationRange: 7,
			systemWIPLimit: 6,
			parentOverrideAdditionalFieldDefinitionId: null,
			dependencyOverrideAdditionalFieldDefinitionId: null,
			ignoreDependencies: false,
			sizeEstimateAdditionalFieldDefinitionId: null,
			featureOwnerAdditionalFieldDefinitionId: null,
			stateMappings: [],
			overrideRealChildCountStates: [],
			usePercentileToCalculateDefaultAmountOfWorkItems: false,
			defaultWorkItemPercentile: 85,
			percentileHistoryInDays: 30,
			doneItemsCutoffDays: 0,
			processBehaviourChartBaselineStartDate: null,
			processBehaviourChartBaselineEndDate: null,
			estimationAdditionalFieldDefinitionId: null,
			estimationUnit: null,
			useNonNumericEstimation: false,
			estimationCategoryValues: [],
			stalenessThresholdDays: 0,
			blockedStalenessThresholdDays: 0,
		});
		mockWorkTrackingSystemService.getConfiguredWorkTrackingSystems.mockResolvedValue(
			[],
		);
		mockTeamService.getTeams.mockResolvedValue([]);
	});

	it("renders CreateUpperUnitWizard for new portfolio without cloneFrom", async () => {
		renderEditUpperUnitWithContext();
		await waitFor(() => {
			expect(
				screen.getByTestId("create-upper-unit-wizard"),
			).toBeInTheDocument();
		});
		expect(
			screen.queryByTestId("modify-project-settings"),
		).not.toBeInTheDocument();
	});

	it("titles a new unit and an edited unit with the word of the level in the address", async () => {
		mockParams = { level: "3" };
		const { unmount } = renderEditUpperUnitWithContext();
		expect(await screen.findByText("Create Program")).toBeInTheDocument();
		unmount();

		mockParams = { level: "3", id: "42" };
		renderEditUpperUnitWithContext();
		await waitFor(() => {
			expect(lastFormTitle.value).toBe("Update Program");
		});
	});

	it("checks the settings against the level of the address before they are saved", async () => {
		mockParams = { level: "3", id: "42" };
		mockUnitService.validateUnit.mockResolvedValue(true);
		const settings = { id: 42, name: "Strategy" } as IPortfolioSettings;
		renderEditUpperUnitWithContext();
		await waitFor(() => {
			expect(renderedForm.validateProjectSettings).toBeDefined();
		});

		await expect(
			renderedForm.validateProjectSettings?.(settings),
		).resolves.toBe(true);
		expect(mockUnitService.validateUnit).toHaveBeenCalledWith(3, settings);
	});

	it("renders ModifyUpperUnitSettings for edit mode", async () => {
		mockParams = { id: "42", level: "2" };
		renderEditUpperUnitWithContext();
		await waitFor(() => {
			expect(screen.getByTestId("modify-project-settings")).toBeInTheDocument();
		});
		expect(
			screen.queryByTestId("create-upper-unit-wizard"),
		).not.toBeInTheDocument();
	});

	it("renders CreateUpperUnitWizard when cloneFrom is not a number", async () => {
		globalThis.location.search = "?cloneFrom=abc";
		mockGet.mockReturnValue("abc");
		renderEditUpperUnitWithContext();
		await waitFor(() => {
			expect(
				screen.getByTestId("create-upper-unit-wizard"),
			).toBeInTheDocument();
		});
		expect(
			screen.queryByTestId("modify-project-settings"),
		).not.toBeInTheDocument();
	});

	it("renders ModifyUpperUnitSettings when cloneFrom param is present", async () => {
		globalThis.location.search = "?cloneFrom=5";
		mockGet.mockReturnValue("5");
		renderEditUpperUnitWithContext();
		await waitFor(() => {
			expect(screen.getByTestId("modify-project-settings")).toBeInTheDocument();
		});
		expect(
			screen.queryByTestId("create-upper-unit-wizard"),
		).not.toBeInTheDocument();
	});

	describe("settings loaded into the form", () => {
		const sourceSettings = {
			id: 5,
			name: "Ocean Explorer",
			percentileHistoryInDays: 45,
			defaultAmountOfWorkItemsPerFeature: 8,
		} as IPortfolioSettings;

		const loadSettingsThroughForm = async () => {
			await waitFor(() => {
				expect(renderedForm.getProjectSettings).toBeDefined();
			});
			return renderedForm.getProjectSettings?.();
		};

		it("loads the stored settings of the Portfolio being edited unchanged", async () => {
			mockParams = { id: "7", level: "2" };
			mockUnitService.getUnitSettings.mockResolvedValue(sourceSettings);

			renderEditUpperUnitWithContext();
			const loaded = await loadSettingsThroughForm();

			expect(mockUnitService.getUnitSettings).toHaveBeenCalledWith(2, 7);
			expect(loaded).toEqual(sourceSettings);
		});

		it("loads a copy of the clone source as a new unsaved Portfolio", async () => {
			globalThis.location.search = "?cloneFrom=5";
			mockGet.mockImplementation((key: string) =>
				key === "cloneFrom" ? "5" : null,
			);
			mockUnitService.getUnitSettings.mockResolvedValue(sourceSettings);

			renderEditUpperUnitWithContext();
			const loaded = await loadSettingsThroughForm();

			expect(mockUnitService.getUnitSettings).toHaveBeenCalledWith(2, 5);
			expect(loaded).toEqual({
				...sourceSettings,
				id: 0,
				name: "Copy of Ocean Explorer",
			});
		});
	});

	describe("RBAC guard", () => {
		it("renders no-access alert and hides wizard when user is not SystemAdmin", async () => {
			mockRbacGate = { allowed: false, isLoading: false };
			renderEditUpperUnitWithContext();
			await waitFor(() => {
				expect(
					screen.getByTestId("portfolio-edit-no-access-alert"),
				).toBeInTheDocument();
			});
			expect(
				screen.queryByTestId("create-upper-unit-wizard"),
			).not.toBeInTheDocument();
			expect(
				screen.queryByTestId("modify-project-settings"),
			).not.toBeInTheDocument();
			const backLink = screen.getByRole("link", { name: /back to overview/i });
			expect(backLink).toHaveAttribute("href", "/");
		});

		it("renders wizard form and hides alert when user is allowed", async () => {
			mockRbacGate = { allowed: true, isLoading: false };
			renderEditUpperUnitWithContext();
			await waitFor(() => {
				expect(
					screen.getByTestId("create-upper-unit-wizard"),
				).toBeInTheDocument();
			});
			expect(
				screen.queryByTestId("portfolio-edit-no-access-alert"),
			).not.toBeInTheDocument();
		});

		it("renders neither alert nor form while RBAC summary is loading", () => {
			mockRbacGate = { allowed: false, isLoading: true };
			renderEditUpperUnitWithContext();
			expect(
				screen.queryByTestId("portfolio-edit-no-access-alert"),
			).not.toBeInTheDocument();
			expect(
				screen.queryByTestId("create-upper-unit-wizard"),
			).not.toBeInTheDocument();
			expect(
				screen.queryByTestId("modify-project-settings"),
			).not.toBeInTheDocument();
		});

		it("renders wizard form in PERMISSIVE_SUMMARY case where allowed defaults to true", async () => {
			mockRbacGate = { allowed: true, isLoading: false };
			renderEditUpperUnitWithContext();
			await waitFor(() => {
				expect(
					screen.getByTestId("create-upper-unit-wizard"),
				).toBeInTheDocument();
			});
			expect(
				screen.queryByTestId("portfolio-edit-no-access-alert"),
			).not.toBeInTheDocument();
		});
	});
	describe("connections that can fill the level", () => {
		const connectionOn = (
			name: string,
			workTrackingSystem: string,
			highestFillablePlace: number | null,
		) => ({
			id: name.length,
			name,
			workTrackingSystem,
			highestFillablePlace,
			authenticationMethodKey: "none",
			workTrackingSystemGetDataRetrievalDisplayName: () => "Query",
			options: [],
			additionalFieldDefinitions: [],
			writeBackMappingDefinitions: [],
		});

		const jira = connectionOn("Jira Cloud", "Jira", null);
		const azure = connectionOn("ADO main", "AzureDevOps", null);
		const linear = connectionOn("Linear team", "Linear", 2);
		const serviceNow = connectionOn("ServiceNow ITSM", "ServiceNow", 1);

		const createOnLevel = (level: string) => {
			wizardShown.real = true;
			mockParams = { id: undefined, level };
			return renderEditUpperUnitWithContext();
		};

		it("lists only the connections that can fill the level of the unit being created", async () => {
			mockWorkTrackingSystemService.getConfiguredWorkTrackingSystems.mockResolvedValue(
				[jira, linear, serviceNow, azure],
			);

			createOnLevel("3");

			expect(
				await screen.findByRole("button", { name: "Jira Cloud" }),
			).toBeInTheDocument();
			expect(
				screen.getByRole("button", { name: "ADO main" }),
			).toBeInTheDocument();
			expect(
				screen.queryByRole("button", { name: "Linear team" }),
			).not.toBeInTheDocument();
			expect(
				screen.queryByRole("button", { name: "ServiceNow ITSM" }),
			).not.toBeInTheDocument();
		});

		it("lists a connection that reaches up to the level of the unit being created", async () => {
			mockWorkTrackingSystemService.getConfiguredWorkTrackingSystems.mockResolvedValue(
				[jira, linear, serviceNow],
			);

			createOnLevel("2");

			expect(
				await screen.findByRole("button", { name: "Linear team" }),
			).toBeInTheDocument();
			expect(
				screen.getByRole("button", { name: "Jira Cloud" }),
			).toBeInTheDocument();
			expect(
				screen.queryByRole("button", { name: "ServiceNow ITSM" }),
			).not.toBeInTheDocument();
		});

		it("says no connection can fill the level, what each configured tracker fills and where to add one", async () => {
			mockWorkTrackingSystemService.getConfiguredWorkTrackingSystems.mockResolvedValue(
				[linear, serviceNow],
			);

			createOnLevel("3");

			const text = (await screen.findByText(/No connection can fill/))
				.textContent;
			expect(text).toContain("No connection can fill the Program level.");
			expect(text).toContain("ServiceNow fills only the Squad level");
			expect(text).toContain("Linear up to the Initiative level");
			expect(text).toContain("Settings > Connections");
			expect(
				screen.queryByRole("button", { name: "Linear team" }),
			).not.toBeInTheDocument();
		});

		it("names only the trackers that are configured when it says no connection can fill the level", async () => {
			mockWorkTrackingSystemService.getConfiguredWorkTrackingSystems.mockResolvedValue(
				[linear],
			);

			createOnLevel("3");

			const text = (await screen.findByText(/No connection can fill/))
				.textContent;
			expect(text).toContain("Linear up to the Initiative level");
			expect(text).not.toContain("ServiceNow");
		});

		it("says the connections could not be loaded instead of showing an empty list", async () => {
			mockWorkTrackingSystemService.getConfiguredWorkTrackingSystems.mockRejectedValue(
				new Error("network down"),
			);

			createOnLevel("3");

			expect(
				await screen.findByText(
					"Could not load the connections. Reload the page to try again.",
				),
			).toBeInTheDocument();
			expect(
				screen.queryByText(/No connection can fill/),
			).not.toBeInTheDocument();
		});

		const editLevelThreeUnit = () => {
			formShown.real = true;
			mockParams = { id: "5", level: "3" };
			mockUnitService.getUnitSettings.mockResolvedValue({
				...createMockProjectSettings(),
				id: 5,
				name: "Checkout",
				workTrackingSystemConnectionId: jira.id,
			});
			return renderEditUpperUnitWithContext();
		};

		it("offers an existing unit's edit form only the connections that can fill its level", async () => {
			mockWorkTrackingSystemService.getConfiguredWorkTrackingSystems.mockResolvedValue(
				[jira, linear, serviceNow, azure],
			);

			editLevelThreeUnit();
			fireEvent.mouseDown(await screen.findByRole("combobox"));

			expect(
				await screen.findByRole("option", { name: "ADO main" }),
			).toBeInTheDocument();
			expect(
				screen.getByRole("option", { name: "Jira Cloud" }),
			).toBeInTheDocument();
			expect(
				screen.queryByRole("option", { name: "Linear team" }),
			).not.toBeInTheDocument();
			expect(
				screen.queryByRole("option", { name: "ServiceNow ITSM" }),
			).not.toBeInTheDocument();
		});

		it("says the connections could not be loaded on an existing unit's edit form instead of showing an empty list", async () => {
			mockWorkTrackingSystemService.getConfiguredWorkTrackingSystems.mockRejectedValue(
				new Error("network down"),
			);

			editLevelThreeUnit();

			expect(
				await screen.findByText(
					"Could not load the connections. Reload the page to try again.",
				),
			).toBeInTheDocument();
			expect(screen.queryByRole("combobox")).not.toBeInTheDocument();
		});
	});
});
