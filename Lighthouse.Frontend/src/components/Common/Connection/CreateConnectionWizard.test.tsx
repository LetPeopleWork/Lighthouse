import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ILicenseStatus } from "../../../models/ILicenseStatus";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import type {
	EnteredConnection,
	SavedConnection,
} from "../../../models/WorkTracking/EnteredConnection";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ILicensingService } from "../../../services/Api/LicensingService";
import type { IOAuthService } from "../../../services/Api/OAuthService";
import type { IPortfolioService } from "../../../services/Api/PortfolioService";
import type { ITeamService } from "../../../services/Api/TeamService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
	createMockOAuthService,
	createMockSystemInfoService,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import CreateConnectionWizard from "./CreateConnectionWizard";
import { SECRET_HANDLING_NOTICE_TEST_ID } from "./SecretHandlingNotice";

vi.mock("../../../pages/Settings/Connections/AdditionalFieldsEditor", () => ({
	default: () => <div data-testid="additional-fields-editor" />,
}));

const openOAuthPopupMock = vi.fn();

vi.mock("../../../hooks/useOAuthPopup", () => ({
	useOAuthPopup: () => ({ openOAuthPopup: openOAuthPopupMock }),
}));

const mockAdoSystem = new WorkTrackingSystemConnection({
	id: 0,
	name: "Azure DevOps",
	workTrackingSystem: "AzureDevOps",
	options: [
		{
			key: "Url",
			value: "",
			isSecret: false,
			isOptional: false,
		},
		{
			key: "AccessToken",
			value: "",
			isSecret: true,
			isOptional: false,
		},
		{
			key: "RequestTimeoutInSeconds",
			value: "100",
			isSecret: false,
			isOptional: true,
		},
	],
	availableAuthenticationMethods: [
		{
			key: "ado.pat",
			displayName: "Personal Access Token",
			options: [
				{
					key: "Url",
					displayName: "Organization URL",
					isSecret: false,
					isOptional: false,
				},
				{
					key: "AccessToken",
					displayName: "Access Token",
					isSecret: true,
					isOptional: false,
				},
			],
		},
	],
	additionalFieldDefinitions: [],
	authenticationMethodKey: "ado.pat",
});

const mockJiraSystem = new WorkTrackingSystemConnection({
	id: 0,
	name: "Jira",
	workTrackingSystem: "Jira",
	options: [
		{
			key: "Url",
			value: "",
			isSecret: false,
			isOptional: false,
		},
		{
			key: "Username",
			value: "",
			isSecret: false,
			isOptional: true,
		},
		{
			key: "ApiToken",
			value: "",
			isSecret: true,
			isOptional: false,
		},
		{
			key: "RequestTimeoutInSeconds",
			value: "100",
			isSecret: false,
			isOptional: true,
		},
		{
			key: "IssuesPerRequest",
			value: "1000",
			isSecret: false,
			isOptional: true,
		},
	],
	availableAuthenticationMethods: [
		{
			key: "jira.cloud",
			displayName: "Jira Cloud",
			options: [
				{
					key: "Url",
					displayName: "Jira URL",
					isSecret: false,
					isOptional: false,
				},
				{
					key: "Username",
					displayName: "Username",
					isSecret: false,
					isOptional: false,
				},
				{
					key: "ApiToken",
					displayName: "API Token",
					isSecret: true,
					isOptional: false,
				},
			],
		},
		{
			key: "jira.datacenter",
			displayName: "Jira Data Center",
			options: [
				{
					key: "Url",
					displayName: "Jira URL",
					isSecret: false,
					isOptional: false,
				},
				{
					key: "PersonalAccessToken",
					displayName: "Personal Access Token",
					isSecret: true,
					isOptional: false,
				},
			],
		},
	],
	additionalFieldDefinitions: [],
	authenticationMethodKey: "jira.cloud",
});

const mockJiraSystemWithOAuth = new WorkTrackingSystemConnection({
	id: 0,
	name: "Jira",
	workTrackingSystem: "Jira",
	options: [],
	availableAuthenticationMethods: [
		{
			key: "jira.cloud",
			displayName: "Jira Cloud (API Token)",
			options: [
				{
					key: "ApiToken",
					displayName: "API Token",
					isSecret: true,
					isOptional: false,
				},
			],
		},
		{
			key: "jira.oauth",
			displayName: "Jira Cloud (OAuth)",
			isPremium: true,
			options: [
				{
					key: "Jira Url",
					displayName: "Jira URL",
					isSecret: false,
					isOptional: false,
				},
				{
					key: "oauth.clientId",
					displayName: "Client ID",
					isSecret: false,
					isOptional: false,
				},
				{
					key: "oauth.clientSecret",
					displayName: "Client Secret",
					isSecret: true,
					isOptional: false,
				},
			],
		},
	],
	additionalFieldDefinitions: [],
	authenticationMethodKey: "jira.cloud",
});

const createLicensingService = (
	canUsePremiumFeatures: boolean,
): ILicensingService => {
	const status: ILicenseStatus = {
		hasLicense: canUsePremiumFeatures,
		isValid: canUsePremiumFeatures,
		canUsePremiumFeatures,
	};
	return {
		getLicenseStatus: vi.fn().mockResolvedValue(status),
		importLicense: vi.fn(),
		clearLicense: vi.fn(),
	};
};

const mockLinearSystem = new WorkTrackingSystemConnection({
	id: 0,
	name: "Linear",
	workTrackingSystem: "Linear",
	options: [],
	availableAuthenticationMethods: [
		{
			key: "linear.apikey",
			displayName: "API Key",
			options: [
				{
					key: "ApiKey",
					displayName: "API Key",
					isSecret: true,
					isOptional: false,
				},
			],
		},
	],
	additionalFieldDefinitions: [],
	authenticationMethodKey: "linear.apikey",
});

const passTheItemTypesStep = async (
	user: ReturnType<typeof userEvent.setup>,
) => {
	await waitFor(() => {
		expect(screen.getByRole("button", { name: /^Next$/ })).toBeEnabled();
	});
	await user.click(screen.getByRole("button", { name: /^Next$/ }));
};

const createQueryClient = () =>
	new QueryClient({
		defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
	});

interface RenderOptions {
	supportedSystems?: WorkTrackingSystemConnection[];
	validateConnection?: (conn: unknown) => Promise<IConnectionValidationResult>;
	saveConnection?: (conn: EnteredConnection) => Promise<SavedConnection>;
	onCancel?: () => void;
	onComplete?: () => void;
	canUsePremiumFeatures?: boolean;
	baseUrl?: string | null;
	oauthService?: IOAuthService;
	initialUrl?: string;
	deleteConnection?: (id: number) => Promise<void>;
}

const renderWizard = (options: RenderOptions = {}) => {
	const {
		supportedSystems = [mockAdoSystem, mockJiraSystem, mockLinearSystem],
		validateConnection = vi.fn().mockResolvedValue({ isValid: true }),
		saveConnection = vi
			.fn()
			.mockImplementation(async (conn: EnteredConnection) => conn),
		onCancel = vi.fn(),
		onComplete = vi.fn(),
		canUsePremiumFeatures = true,
		baseUrl,
		oauthService = createMockOAuthService(),
		initialUrl = "/settings/connections/new",
		deleteConnection = vi.fn().mockResolvedValue(undefined),
	} = options;

	const mockTerminologyService = createMockTerminologyService();
	vi.mocked(mockTerminologyService.getAllTerminology).mockResolvedValue([
		{
			id: 1,
			key: "workTrackingSystem",
			defaultValue: "Work Tracking System",
			description: "",
			value: "Work Tracking System",
		},
	]);

	const mockSystemInfoService = createMockSystemInfoService();
	vi.mocked(mockSystemInfoService.getSystemInfo).mockResolvedValue({
		os: "test",
		runtime: "test",
		architecture: "test",
		processId: 0,
		databaseProvider: "sqlite",
		databaseConnection: null,
		logPath: null,
		baseUrl: baseUrl ?? undefined,
	});

	const mockTeamService = {
		getTeams: vi.fn().mockResolvedValue([]),
	} as unknown as ITeamService;
	const mockPortfolioService = {
		getPortfolios: vi.fn().mockResolvedValue([]),
	} as unknown as IPortfolioService;

	const connectionsApi = {
		...createMockConnectionsApi(),
		deleteConnection,
	};

	const mockApiServiceContext = createMockApiServiceContext({
		terminologyService: mockTerminologyService,
		licensingService: createLicensingService(canUsePremiumFeatures),
		systemInfoService: mockSystemInfoService,
		teamService: mockTeamService,
		portfolioService: mockPortfolioService,
		oauthService,
		connectionsApi,
		connectionMappingService: {
			getProposals: vi.fn().mockResolvedValue([{ level: 1, types: ["Story"] }]),
			setStartingTypes: vi.fn().mockResolvedValue(undefined),
		},
	});

	const onDraftDeleted = vi.fn();
	render(
		<QueryClientProvider client={createQueryClient()}>
			<MemoryRouter initialEntries={[initialUrl]}>
				<ApiServiceContext.Provider value={mockApiServiceContext}>
					<TerminologyProvider>
						<CreateConnectionWizard
							trackers={{ status: "ready", trackers: supportedSystems }}
							validateConnection={validateConnection}
							saveConnection={saveConnection}
							onDraftDeleted={onDraftDeleted}
							onCancel={onCancel}
							onComplete={onComplete}
						/>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</QueryClientProvider>,
	);

	return {
		validateConnection,
		saveConnection,
		onCancel,
		onComplete,
		deleteConnection,
		onDraftDeleted,
	};
};

describe("CreateConnectionWizard", () => {
	beforeEach(() => {
		vi.clearAllMocks();
		openOAuthPopupMock.mockReset();
	});

	describe("Step 1: Choose Type", () => {
		it("advances to step 2 when a system type is selected", async () => {
			const user = userEvent.setup();
			renderWizard();
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Azure DevOps/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Azure DevOps/i }));
			await waitFor(() => {
				expect(screen.getByLabelText("Organization URL")).toBeInTheDocument();
				expect(screen.getByLabelText("Access Token")).toBeInTheDocument();
			});
			for (const step of [
				"Choose Type",
				"Configuration",
				"Item types per level",
				"Name & Create",
			]) {
				expect(screen.getByText(step)).toBeInTheDocument();
			}
		});
	});

	describe("Step 2: Configuration & Options", () => {
		const goToStep2 = async () => {
			const user = userEvent.setup();
			const mocks = renderWizard();
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Azure DevOps/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Azure DevOps/i }));
			await waitFor(() => {
				expect(screen.getByLabelText("Access Token")).toBeInTheDocument();
			});
			return { user, ...mocks };
		};

		it("disables Next button when required auth fields are empty", async () => {
			await goToStep2();
			// Auth field should be empty initially — rendered but unfilled
			const nextButton = screen.getByRole("button", { name: /Next/i });
			expect(nextButton).toBeDisabled();
		});

		it("renders required non-auth options in configuration step", async () => {
			const systemWithRequiredNonAuth = new WorkTrackingSystemConnection({
				id: 0,
				name: "Custom System",
				workTrackingSystem: "AzureDevOps",
				options: [
					{ key: "AccessToken", value: "", isSecret: true, isOptional: false },
					{
						key: "RequiredSetting",
						value: "",
						isSecret: false,
						isOptional: false,
					},
					{
						key: "OptionalSetting",
						value: "default",
						isSecret: false,
						isOptional: true,
					},
				],
				availableAuthenticationMethods: [
					{
						key: "ado.pat",
						displayName: "Personal Access Token",
						options: [
							{
								key: "AccessToken",
								displayName: "Access Token",
								isSecret: true,
								isOptional: false,
							},
						],
					},
				],
				additionalFieldDefinitions: [],
				authenticationMethodKey: "ado.pat",
			});
			const user = userEvent.setup();
			renderWizard({ supportedSystems: [systemWithRequiredNonAuth] });
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Custom System/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Custom System/i }));
			await waitFor(() => {
				expect(screen.getByLabelText("Access Token")).toBeInTheDocument();
			});
			// Required non-auth option should be shown
			expect(screen.getByLabelText("RequiredSetting")).toBeInTheDocument();
			// Optional non-auth option should NOT be shown
			expect(
				screen.queryByLabelText("OptionalSetting"),
			).not.toBeInTheDocument();
		});

		it("validates connection on Next and advances to Name & Create on success", async () => {
			const user = userEvent.setup();
			const validateConnection = vi.fn().mockResolvedValue({ isValid: true });
			renderWizard({ validateConnection });
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Azure DevOps/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Azure DevOps/i }));
			await waitFor(() => {
				expect(screen.getByLabelText("Organization URL")).toBeInTheDocument();
			});
			await user.type(
				screen.getByLabelText("Organization URL"),
				"https://dev.azure.com/org",
			);
			await user.type(screen.getByLabelText("Access Token"), "my-token");
			await user.click(screen.getByRole("button", { name: /Next/i }));
			await passTheItemTypesStep(user);
			await waitFor(() => {
				expect(screen.getByLabelText("Connection Name")).toBeInTheDocument();
			});
			expect(validateConnection).toHaveBeenCalledTimes(1);
		});

		it("stays on the step the person went back to when the check passes after that", async () => {
			const user = userEvent.setup();
			let pass: (verdict: IConnectionValidationResult) => void = () => {};
			renderWizard({
				supportedSystems: [mockLinearSystem],
				validateConnection: () =>
					new Promise((resolve) => {
						pass = resolve;
					}),
			});
			await user.click(await screen.findByRole("button", { name: "Linear" }));
			await user.type(screen.getByLabelText("API Key"), "made-up");
			await user.click(screen.getByRole("button", { name: "Next" }));
			await user.click(screen.getByRole("button", { name: "Back" }));

			await act(async () => pass({ isValid: true }));

			expect(
				screen.getByText("Select the type of work tracking system to connect:"),
			).toBeInTheDocument();
			expect(
				screen.queryByRole("button", { name: "Back" }),
			).not.toBeInTheDocument();
			expect(
				screen.queryByTestId(SECRET_HANDLING_NOTICE_TEST_ID),
			).not.toBeInTheDocument();
		});

		it.each([
			[
				"a verdict without a message",
				() => Promise.resolve({ isValid: false }),
			],
			["no answer at all", () => Promise.reject(new Error("Failed to fetch"))],
		])(
			"says that the connection could not be validated and stays there after %s",
			async (_answer, validateConnection) => {
				const user = userEvent.setup();
				renderWizard({
					supportedSystems: [mockLinearSystem],
					validateConnection,
				});
				await user.click(await screen.findByRole("button", { name: "Linear" }));
				await user.type(screen.getByLabelText("API Key"), "made-up");

				await user.click(screen.getByRole("button", { name: "Next" }));

				expect(await screen.findByRole("alert")).toHaveTextContent(
					"Could not validate the connection. Check your settings and try again.",
				);
				expect(screen.getByLabelText("API Key")).toBeInTheDocument();
			},
		);

		it("shows the connector's own explanation when the verdict carries one", async () => {
			const user = userEvent.setup();
			const validateConnection = vi.fn().mockResolvedValue({
				isValid: false,
				code: "authentication_failed",
				message: "Authentication failed for Azure DevOps.",
				technicalDetails: "Azure DevOps returned 401 Unauthorized.",
			});
			renderWizard({ validateConnection });
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Azure DevOps/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Azure DevOps/i }));
			await waitFor(() => {
				expect(screen.getByLabelText("Organization URL")).toBeInTheDocument();
			});
			await user.type(
				screen.getByLabelText("Organization URL"),
				"https://dev.azure.com/org",
			);
			await user.type(screen.getByLabelText("Access Token"), "my-token");
			await user.click(screen.getByRole("button", { name: /Next/i }));
			await waitFor(() => {
				expect(
					screen.getByText("Authentication failed for Azure DevOps."),
				).toBeInTheDocument();
				expect(
					screen.getByText(/Azure DevOps returned 401 Unauthorized\./i),
				).toBeInTheDocument();
			});
			// Still on the Auth step: an explained refusal is still a refusal.
			expect(screen.getByLabelText("Organization URL")).toBeInTheDocument();
		});

		it("shows detailed backend validation message when validation throws ApiError", async () => {
			const user = userEvent.setup();
			const validateConnection = vi
				.fn()
				.mockRejectedValue(
					new ApiError(
						400,
						"Authentication failed for Azure DevOps.",
						"Check your Personal Access Token permissions and make sure it is still valid.",
					),
				);
			renderWizard({ validateConnection });
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Azure DevOps/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Azure DevOps/i }));
			await waitFor(() => {
				expect(screen.getByLabelText("Organization URL")).toBeInTheDocument();
			});
			await user.type(
				screen.getByLabelText("Organization URL"),
				"https://dev.azure.com/org",
			);
			await user.type(screen.getByLabelText("Access Token"), "my-token");
			await user.click(screen.getByRole("button", { name: /Next/i }));
			await waitFor(() => {
				expect(
					screen.getByText("Authentication failed for Azure DevOps."),
				).toBeInTheDocument();
				expect(
					screen.getByText(
						/Check your Personal Access Token permissions and make sure it is still valid\./i,
					),
				).toBeInTheDocument();
			});
		});

		it("renders auth method selector when system has multiple auth methods", async () => {
			const user = userEvent.setup();
			renderWizard();
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Jira/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Jira/i }));
			await waitFor(() => {
				// Should see auth method selector with Jira Cloud as default
				expect(screen.getByLabelText("Username")).toBeInTheDocument();
			});
		});
	});

	// These drive a popup handshake through several awaited renders and land close enough to the 5s
	// default that adding tests anywhere else in the suite pushes them over it. The time is the suite
	// being loaded, not the wizard being slow.
	describe("Step 2: OAuth premium-gated authentication method", {
		timeout: 20000,
	}, () => {
		const goToOAuthStep2 = async (options: RenderOptions = {}) => {
			const user = userEvent.setup();
			renderWizard({
				supportedSystems: [mockJiraSystemWithOAuth],
				...options,
			});
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Jira/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Jira/i }));
			const select = await screen.findByRole("combobox");
			await user.click(select);
			await user.click(await screen.findByRole("option", { name: /OAuth/i }));
		};

		it("renders read-only Callback URL field derived from server BaseUrl when Premium", async () => {
			await goToOAuthStep2({
				canUsePremiumFeatures: true,
				baseUrl: "https://lighthouse.example.com",
			});

			const callback =
				await screen.findByLabelText<HTMLInputElement>("Callback URL");
			expect(callback).toHaveAttribute("readonly");
			expect(callback.value).toBe(
				"https://lighthouse.example.com/api/oauth/callback",
			);
			expect(
				screen.queryByText(/Your callback URL may be incorrect/i),
			).not.toBeInTheDocument();
		});

		it("renders the BaseUrl warning when Premium but no BaseUrl configured", async () => {
			await goToOAuthStep2({
				canUsePremiumFeatures: true,
				baseUrl: null,
			});

			expect(
				await screen.findByText(/Your callback URL may be incorrect/i),
			).toBeInTheDocument();
			expect(screen.getByText(/Set Lighthouse:BaseUrl/i)).toBeInTheDocument();
		});

		it("an address changed after the sign-in is stored before the next sign-in starts, so the finished connection stays signed in", async () => {
			const user = userEvent.setup();
			// Like the server: storing another address signs the connection out.
			const tracker = {
				storedAddress: "",
				signedInAt: null as string | null,
				created: 0,
			};
			const saveConnection = (sent: EnteredConnection) => {
				const address =
					sent.options.find((option) => option.key === "Jira Url")?.value ?? "";
				if (sent.id === null) {
					tracker.created += 1;
				}
				if (address !== tracker.storedAddress) {
					tracker.signedInAt = null;
				}
				tracker.storedAddress = address;
				return Promise.resolve(
					new WorkTrackingSystemConnection({ ...sent, id: 88 }),
				);
			};
			openOAuthPopupMock.mockImplementation(() => {
				tracker.signedInAt = tracker.storedAddress;
				return Promise.resolve({ status: "success", connectionId: 88 });
			});
			const oauthService = createMockOAuthService();
			vi.mocked(oauthService.initiateConnect).mockResolvedValue({
				authorizationUrl: "https://auth.atlassian.com/authorize?state=xyz",
			});
			const onComplete = vi.fn();
			const fillIn = async (label: string, value: string) => {
				await user.clear(screen.getByLabelText(label));
				await user.click(screen.getByLabelText(label));
				await user.paste(value);
			};
			const signIn = async () => {
				await user.click(screen.getByRole("button", { name: "Next" }));
				await waitFor(() =>
					expect(screen.queryByLabelText("Jira URL")).not.toBeInTheDocument(),
				);
			};

			await goToOAuthStep2({ saveConnection, oauthService, onComplete });
			await fillIn("Jira URL", "https://first.example.com");
			await fillIn("Client ID", "stub-client-id");
			await fillIn("Client Secret", "stub-client-secret");
			await signIn();
			await user.click(screen.getByRole("button", { name: "Back" }));
			await fillIn("Jira URL", "https://second.example.com");
			await signIn();
			await passTheItemTypesStep(user);
			await user.click(await screen.findByRole("button", { name: "Create" }));

			await waitFor(() => expect(onComplete).toHaveBeenCalled());
			expect(tracker).toEqual({
				storedAddress: "https://second.example.com",
				signedInAt: "https://second.example.com",
				created: 1,
			});
		});

		it("renders the popup-blocked alert on step 2 and re-enables Connect when the OAuth popup is blocked", async () => {
			const user = userEvent.setup();
			const savedDraft = new WorkTrackingSystemConnection({
				id: 88,
				name: "Jira",
				workTrackingSystem: "Jira",
				options: [],
				availableAuthenticationMethods:
					mockJiraSystemWithOAuth.availableAuthenticationMethods,
				additionalFieldDefinitions: [],
				authenticationMethodKey: "jira.oauth",
			});
			const saveConnection = vi.fn().mockResolvedValue(savedDraft);
			const oauthService = createMockOAuthService();
			vi.mocked(oauthService.initiateConnect).mockResolvedValue({
				authorizationUrl: "https://auth.atlassian.com/authorize?state=xyz",
			});
			const deleteConnection = vi.fn().mockResolvedValue(undefined);

			openOAuthPopupMock.mockResolvedValue({ status: "popup_blocked" });

			const { onDraftDeleted } = renderWizard({
				supportedSystems: [mockJiraSystemWithOAuth],
				canUsePremiumFeatures: true,
				baseUrl: "https://lighthouse.example.com",
				saveConnection,
				oauthService,
				deleteConnection,
			});
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Jira/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Jira/i }));
			const select = await screen.findByRole("combobox");
			await user.click(select);
			await user.click(await screen.findByRole("option", { name: /OAuth/i }));

			await user.type(
				await screen.findByLabelText("Jira URL"),
				"https://example.atlassian.net",
			);
			await user.type(
				await screen.findByLabelText("Client ID"),
				"stub-client-id",
			);
			await user.type(
				await screen.findByLabelText("Client Secret"),
				"stub-client-secret",
			);

			await user.click(screen.getByRole("button", { name: /Next/i }));

			expect(await screen.findByRole("alert")).toHaveTextContent(
				/blocked the OAuth popup/i,
			);

			expect(
				screen.queryByLabelText(/Connection Name/i),
			).not.toBeInTheDocument();
			expect(screen.getByLabelText("Jira URL")).toBeInTheDocument();
			expect(screen.getByRole("button", { name: /Next/i })).toBeEnabled();

			await waitFor(() => {
				expect(deleteConnection).toHaveBeenCalledWith(88);
			});
			await waitFor(() => expect(onDraftDeleted).toHaveBeenCalledTimes(1));
		});

		it("deletes the draft connection when the OAuth popup resolves with cancelled", async () => {
			const user = userEvent.setup();
			const savedDraft = new WorkTrackingSystemConnection({
				id: 99,
				name: "Jira",
				workTrackingSystem: "Jira",
				options: [],
				availableAuthenticationMethods:
					mockJiraSystemWithOAuth.availableAuthenticationMethods,
				additionalFieldDefinitions: [],
				authenticationMethodKey: "jira.oauth",
			});
			const saveConnection = vi.fn().mockResolvedValue(savedDraft);
			const oauthService = createMockOAuthService();
			vi.mocked(oauthService.initiateConnect).mockResolvedValue({
				authorizationUrl: "https://auth.atlassian.com/authorize?state=xyz",
			});
			const deleteConnection = vi.fn().mockResolvedValue(undefined);

			openOAuthPopupMock.mockResolvedValue({ status: "cancelled" });

			renderWizard({
				supportedSystems: [mockJiraSystemWithOAuth],
				canUsePremiumFeatures: true,
				baseUrl: "https://lighthouse.example.com",
				saveConnection,
				oauthService,
				deleteConnection,
			});
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Jira/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Jira/i }));
			const select = await screen.findByRole("combobox");
			await user.click(select);
			await user.click(await screen.findByRole("option", { name: /OAuth/i }));

			await user.type(
				await screen.findByLabelText("Jira URL"),
				"https://example.atlassian.net",
			);
			await user.type(
				await screen.findByLabelText("Client ID"),
				"stub-client-id",
			);
			await user.type(
				await screen.findByLabelText("Client Secret"),
				"stub-client-secret",
			);

			await user.click(screen.getByRole("button", { name: /Next/i }));

			expect(await screen.findByRole("alert")).toHaveTextContent(
				/OAuth was cancelled/i,
			);

			await waitFor(() => {
				expect(deleteConnection).toHaveBeenCalledWith(99);
			});
		});

		it("deletes the draft connection when the OAuth popup resolves with error", async () => {
			const user = userEvent.setup();
			const savedDraft = new WorkTrackingSystemConnection({
				id: 77,
				name: "Jira",
				workTrackingSystem: "Jira",
				options: [],
				availableAuthenticationMethods:
					mockJiraSystemWithOAuth.availableAuthenticationMethods,
				additionalFieldDefinitions: [],
				authenticationMethodKey: "jira.oauth",
			});
			const saveConnection = vi.fn().mockResolvedValue(savedDraft);
			const oauthService = createMockOAuthService();
			vi.mocked(oauthService.initiateConnect).mockResolvedValue({
				authorizationUrl: "https://auth.atlassian.com/authorize?state=xyz",
			});
			const deleteConnection = vi.fn().mockResolvedValue(undefined);

			openOAuthPopupMock.mockResolvedValue({
				status: "error",
				reason: "access_denied",
			});

			renderWizard({
				supportedSystems: [mockJiraSystemWithOAuth],
				canUsePremiumFeatures: true,
				baseUrl: "https://lighthouse.example.com",
				saveConnection,
				oauthService,
				deleteConnection,
			});
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Jira/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Jira/i }));
			const select = await screen.findByRole("combobox");
			await user.click(select);
			await user.click(await screen.findByRole("option", { name: /OAuth/i }));

			await user.type(
				await screen.findByLabelText("Jira URL"),
				"https://example.atlassian.net",
			);
			await user.type(
				await screen.findByLabelText("Client ID"),
				"stub-client-id",
			);
			await user.type(
				await screen.findByLabelText("Client Secret"),
				"stub-client-secret",
			);

			await user.click(screen.getByRole("button", { name: /Next/i }));

			await waitFor(() => {
				expect(deleteConnection).toHaveBeenCalledWith(77);
			});
		});

		it("creates a fresh draft on the next Connect click after a non-success popup result", async () => {
			const user = userEvent.setup();
			const firstDraft = new WorkTrackingSystemConnection({
				id: 101,
				name: "Jira",
				workTrackingSystem: "Jira",
				options: [],
				availableAuthenticationMethods:
					mockJiraSystemWithOAuth.availableAuthenticationMethods,
				additionalFieldDefinitions: [],
				authenticationMethodKey: "jira.oauth",
			});
			const secondDraft = new WorkTrackingSystemConnection({
				id: 202,
				name: "Jira",
				workTrackingSystem: "Jira",
				options: [],
				availableAuthenticationMethods:
					mockJiraSystemWithOAuth.availableAuthenticationMethods,
				additionalFieldDefinitions: [],
				authenticationMethodKey: "jira.oauth",
			});
			const saveConnection = vi
				.fn()
				.mockResolvedValueOnce(firstDraft)
				.mockResolvedValueOnce(secondDraft);
			const oauthService = createMockOAuthService();
			vi.mocked(oauthService.initiateConnect).mockResolvedValue({
				authorizationUrl: "https://auth.atlassian.com/authorize?state=xyz",
			});
			const deleteConnection = vi.fn().mockResolvedValue(undefined);

			openOAuthPopupMock.mockResolvedValueOnce({ status: "cancelled" });
			openOAuthPopupMock.mockResolvedValueOnce({
				status: "success",
				connectionId: 202,
			});

			renderWizard({
				supportedSystems: [mockJiraSystemWithOAuth],
				canUsePremiumFeatures: true,
				baseUrl: "https://lighthouse.example.com",
				saveConnection,
				oauthService,
				deleteConnection,
			});
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Jira/i }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: /Jira/i }));
			const select = await screen.findByRole("combobox");
			await user.click(select);
			await user.click(await screen.findByRole("option", { name: /OAuth/i }));

			await user.type(
				await screen.findByLabelText("Jira URL"),
				"https://example.atlassian.net",
			);
			await user.type(
				await screen.findByLabelText("Client ID"),
				"stub-client-id",
			);
			await user.type(
				await screen.findByLabelText("Client Secret"),
				"stub-client-secret",
			);

			await user.click(screen.getByRole("button", { name: /Next/i }));

			await waitFor(() => {
				expect(deleteConnection).toHaveBeenCalledWith(101);
			});

			await user.click(screen.getByRole("button", { name: /Next/i }));

			await waitFor(() => {
				expect(saveConnection).toHaveBeenCalledTimes(2);
			});
			expect(oauthService.initiateConnect).toHaveBeenLastCalledWith(
				"jira.oauth",
				202,
			);
		});

		it("renders Upgrade affordance and hides Client ID / Secret when not Premium", async () => {
			await goToOAuthStep2({ canUsePremiumFeatures: false });

			expect(
				await screen.findByText(/Upgrade to Premium/i),
			).toBeInTheDocument();
			expect(screen.queryByLabelText("Client ID")).not.toBeInTheDocument();
			expect(screen.queryByLabelText("Client Secret")).not.toBeInTheDocument();
			expect(screen.queryByLabelText("Callback URL")).not.toBeInTheDocument();
		});
	});

	describe("Step 3: Name & Create", () => {
		const goToStep3 = async (
			saveConnection = vi.fn().mockResolvedValue({ id: 1 }),
		) => {
			const user = userEvent.setup();
			const validateConnection = vi.fn().mockResolvedValue({ isValid: true });
			const { onComplete } = renderWizard({
				validateConnection,
				saveConnection,
			});
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Azure DevOps/i }),
				).toBeInTheDocument();
			});
			// Step 1
			await user.click(screen.getByRole("button", { name: /Azure DevOps/i }));
			await waitFor(() => {
				expect(screen.getByLabelText("Organization URL")).toBeInTheDocument();
			});
			// Step 2 — fill auth and click Next (validates inline)
			await user.type(
				screen.getByLabelText("Organization URL"),
				"https://dev.azure.com/org",
			);
			await user.type(screen.getByLabelText("Access Token"), "my-token");
			await user.click(screen.getByRole("button", { name: /Next/i }));
			await passTheItemTypesStep(user);
			// Step 3 — Name & Create
			await waitFor(() => {
				expect(screen.getByLabelText("Connection Name")).toBeInTheDocument();
			});
			return { user, validateConnection, saveConnection, onComplete };
		};

		it("disables Create button when name is empty", async () => {
			const { user } = await goToStep3();
			const nameInput = screen.getByLabelText("Connection Name");
			await user.clear(nameInput);
			const createButton = screen.getByRole("button", { name: /Create/i });
			expect(createButton).toBeDisabled();
		});

		it("calls saveConnection with assembled DTO on Create click", async () => {
			const { user, saveConnection } = await goToStep3();
			await user.click(screen.getByRole("button", { name: /Create/i }));
			await waitFor(() => {
				expect(saveConnection).toHaveBeenCalledTimes(1);
			});
			const savedConnection = saveConnection.mock.calls[0][0];
			expect(savedConnection.workTrackingSystem).toBe("AzureDevOps");
			expect(savedConnection.name).toBe("Azure DevOps");
			expect(savedConnection.authenticationMethodKey).toBe("ado.pat");
			expect(savedConnection.options).toContainEqual(
				expect.objectContaining({
					key: "RequestTimeoutInSeconds",
					value: "100",
				}),
			);
		});

		it("shows the server's reason on step 3 and stays there when saving fails", async () => {
			const saveConnection = vi
				.fn()
				.mockRejectedValue(
					new ApiError(
						400,
						"A connection with this name already exists.",
						"Pick a different name and try again.",
					),
				);
			const { user, onComplete } = await goToStep3(saveConnection);

			await user.click(screen.getByRole("button", { name: /^Create$/ }));

			await waitFor(() => {
				expect(screen.getByRole("alert")).toHaveTextContent(
					"Could not save the connection: A connection with this name already exists.",
				);
			});
			expect(screen.getByRole("alert")).toHaveTextContent(
				"Pick a different name and try again.",
			);
			await waitFor(() => {
				expect(screen.getByRole("button", { name: /^Create$/ })).toBeEnabled();
			});
			expect(screen.getByLabelText("Connection Name")).toBeInTheDocument();
			expect(onComplete).not.toHaveBeenCalled();
		});

		it("shows a fallback reason on step 3 when saving fails without one", async () => {
			const saveConnection = vi
				.fn()
				.mockRejectedValue(new Error("Failed to fetch"));
			const { user, onComplete } = await goToStep3(saveConnection);

			await user.click(screen.getByRole("button", { name: /^Create$/ }));

			await waitFor(() => {
				expect(screen.getByRole("alert")).toHaveTextContent(
					"Could not save the connection. Check your settings and try again.",
				);
			});
			await waitFor(() => {
				expect(screen.getByRole("button", { name: /^Create$/ })).toBeEnabled();
			});
			expect(onComplete).not.toHaveBeenCalled();
		});

		it("clears the earlier save failure when Create is pressed again", async () => {
			const saveConnection = vi
				.fn()
				.mockRejectedValueOnce(
					new ApiError(400, "A connection with this name already exists."),
				)
				.mockResolvedValueOnce({ id: 1 });
			const { user, onComplete } = await goToStep3(saveConnection);

			await user.click(screen.getByRole("button", { name: /^Create$/ }));
			await waitFor(() => {
				expect(screen.getByRole("alert")).toHaveTextContent(
					"Could not save the connection: A connection with this name already exists.",
				);
			});
			await waitFor(() => {
				expect(screen.getByRole("button", { name: /^Create$/ })).toBeEnabled();
			});

			await user.click(screen.getByRole("button", { name: /^Create$/ }));

			await waitFor(() => {
				expect(onComplete).toHaveBeenCalledTimes(1);
			});
			expect(screen.queryByRole("alert")).not.toBeInTheDocument();
		});

		it("falls back to the general reason when saving is refused (403)", async () => {
			const saveConnection = vi
				.fn()
				.mockRejectedValue(
					new ApiError(403, "You are not allowed to manage connections."),
				);
			const { user, onComplete } = await goToStep3(saveConnection);

			await user.click(screen.getByRole("button", { name: /^Create$/ }));

			await waitFor(() => {
				expect(screen.getByRole("alert")).toHaveTextContent(
					"Could not save the connection. Check your settings and try again.",
				);
			});
			expect(screen.getByRole("alert")).not.toHaveTextContent(
				"You are not allowed to manage connections.",
			);
			expect(onComplete).not.toHaveBeenCalled();
		});
	});

	describe("Cancel", () => {
		it("calls onCancel when Cancel button is clicked", async () => {
			const onCancel = vi.fn();
			renderWizard({ onCancel });
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: /Azure DevOps/i }),
				).toBeInTheDocument();
			});
			const cancelButton = screen.getByRole("button", { name: /Cancel/i });
			await userEvent.click(cancelButton);
			expect(onCancel).toHaveBeenCalledTimes(1);
		});
	});

	describe("Secret-handling notice", () => {
		const systemWithoutCredentials = new WorkTrackingSystemConnection({
			id: 0,
			name: "Azure DevOps",
			workTrackingSystem: "AzureDevOps",
			options: [],
			availableAuthenticationMethods: [
				{
					key: "ado.anonymous",
					displayName: "No Credential",
					options: [
						{
							key: "Url",
							displayName: "Organization URL",
							isSecret: false,
							isOptional: false,
						},
					],
				},
			],
			additionalFieldDefinitions: [],
			authenticationMethodKey: "ado.anonymous",
		});

		const openConfigurationStepFor = async (
			system: WorkTrackingSystemConnection,
			firstFieldLabel: string,
		) => {
			const user = userEvent.setup();
			const mocks = renderWizard({ supportedSystems: [system] });
			await waitFor(() => {
				expect(
					screen.getByRole("button", { name: system.name }),
				).toBeInTheDocument();
			});
			await user.click(screen.getByRole("button", { name: system.name }));
			await waitFor(() => {
				expect(screen.getByLabelText(firstFieldLabel)).toBeInTheDocument();
			});
			return { user, ...mocks };
		};

		it("shows no notice on a step that asks for no credential", async () => {
			await openConfigurationStepFor(
				systemWithoutCredentials,
				"Organization URL",
			);

			expect(
				screen.queryByTestId(SECRET_HANDLING_NOTICE_TEST_ID),
			).not.toBeInTheDocument();
		});

		it("stops showing the notice once the wizard stops asking for a credential", async () => {
			const { user } = await openConfigurationStepFor(
				mockAdoSystem,
				"Access Token",
			);
			await user.type(
				screen.getByLabelText("Organization URL"),
				"https://dev.azure.com/acme",
			);
			await user.type(screen.getByLabelText("Access Token"), "a-token");
			expect(
				screen.getAllByTestId(SECRET_HANDLING_NOTICE_TEST_ID),
			).toHaveLength(1);

			await user.click(screen.getByRole("button", { name: /^Next$/i }));
			await passTheItemTypesStep(user);

			await waitFor(() => {
				expect(screen.getByLabelText("Connection Name")).toBeInTheDocument();
			});
			expect(
				screen.queryByTestId(SECRET_HANDLING_NOTICE_TEST_ID),
			).not.toBeInTheDocument();
		});
	});
});
