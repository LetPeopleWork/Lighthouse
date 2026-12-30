import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { IConnectionsApi } from "../../../modules/connections/ConnectionsApi";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import EditConnectionPage from "./EditConnection";

const mockNavigate = vi.fn();
let mockParamsId: string | undefined;

vi.mock("react-router", async () => {
	const actual = await vi.importActual("react-router");
	return {
		...actual,
		useNavigate: () => mockNavigate,
		useParams: () => ({ id: mockParamsId }),
	};
});

let mockRbacGate: { allowed: boolean; isLoading: boolean } = {
	allowed: true,
	isLoading: false,
};
vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => mockRbacGate,
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		canCreatePortfolio: true,
		canCreateTeam: true,
		createPortfolioTooltip: "",
		createTeamTooltip: "",
	}),
}));

const mockSystem = new WorkTrackingSystemConnection({
	id: 0,
	name: "Azure DevOps",
	workTrackingSystem: "AzureDevOps",
	options: [],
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

const mockConnection = new WorkTrackingSystemConnection({
	id: 42,
	name: "My Existing Connection",
	workTrackingSystem: "AzureDevOps",
	options: [
		{ key: "AccessToken", value: "", isSecret: true, isOptional: false },
	],
	availableAuthenticationMethods: mockSystem.availableAuthenticationMethods,
	additionalFieldDefinitions: [],
	authenticationMethodKey: "ado.pat",
});

const createQueryClient = () =>
	new QueryClient({
		defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
	});

const renderWithContext = (
	connectionsApiOverrides: Partial<IConnectionsApi> = {},
) => {
	const connectionsApi = {
		...createMockConnectionsApi(),
		getTrackers: vi.fn().mockResolvedValue([mockSystem]),
		getConnection: vi.fn().mockResolvedValue(mockConnection),
		...connectionsApiOverrides,
	};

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

	const mockApiServiceContext = createMockApiServiceContext({
		connectionsApi,
		terminologyService: mockTerminologyService,
	});

	return render(
		<QueryClientProvider client={createQueryClient()}>
			<MemoryRouter>
				<ApiServiceContext.Provider value={mockApiServiceContext}>
					<TerminologyProvider>
						<EditConnectionPage />
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</QueryClientProvider>,
	);
};

describe("EditConnectionPage", () => {
	beforeEach(() => {
		vi.clearAllMocks();
		mockParamsId = undefined;
		mockRbacGate = { allowed: true, isLoading: false };
	});

	describe("Create mode (no id param)", () => {
		it("renders loading state initially", () => {
			renderWithContext();
			expect(
				screen.getByTestId("loading-animation-progress-indicator"),
			).toBeInTheDocument();
		});

		it("shows Create title when no id param", async () => {
			renderWithContext();
			await waitFor(() => {
				expect(
					screen.getByText(/Create.*Work Tracking System.*Connection/i),
				).toBeInTheDocument();
			});
		});
	});

	describe("Edit mode (id param present)", () => {
		beforeEach(() => {
			mockParamsId = "42";
		});

		it("shows Update title when id param is provided", async () => {
			renderWithContext();
			await waitFor(() => {
				expect(
					screen.getByText(/Update.*Work Tracking System.*Connection/i),
				).toBeInTheDocument();
			});
		});

		it("pre-fills connection name from the fetched connection", async () => {
			renderWithContext();
			await waitFor(() => {
				const nameInput = screen.getByLabelText("Connection Name");
				expect((nameInput as HTMLInputElement).value).toBe(
					"My Existing Connection",
				);
			});
		});

		it("leads back to the Connections tab even when the connection could not be loaded", async () => {
			mockParamsId = "42";
			renderWithContext({
				getConnection: vi.fn().mockRejectedValue(new Error("down")),
			});

			expect(
				await screen.findByText("Could not load this connection."),
			).toBeVisible();
			expect(
				screen.getByRole("link", { name: "Back to Work Tracking Systems" }),
			).toHaveAttribute("href", "/settings/system/connections");
		});

		it.each([
			["a new connection", undefined],
			["an existing connection", "42"],
		])(
			"keeps the back link above %s in one block, because the app lays the page's blocks out side by side",
			async (_, id) => {
				mockParamsId = id;
				const { container } = renderWithContext();

				expect(
					await screen.findByRole("link", {
						name: "Back to Work Tracking Systems",
					}),
				).toBeVisible();
				expect(container.childElementCount).toBe(1);
			},
		);

		it("renders the ReconnectBanner inline when the loaded connection requiresReconnect", async () => {
			const staleConnection = new WorkTrackingSystemConnection({
				id: 42,
				name: "Stale OAuth Jira",
				workTrackingSystem: "Jira",
				options: [],
				authenticationMethodKey: "jira.oauth",
			});
			staleConnection.requiresReconnect = true;

			renderWithContext({
				getConnection: vi.fn().mockResolvedValue(staleConnection),
			});

			await waitFor(() => {
				expect(
					screen.getByText(
						"Reconnect required — the OAuth refresh token is no longer valid",
					),
				).toBeInTheDocument();
			});
		});
	});

	describe("RBAC guard", () => {
		it("renders no-access alert and hides wizard in create mode when user is not SystemAdmin", async () => {
			mockRbacGate = { allowed: false, isLoading: false };
			renderWithContext();
			await waitFor(() => {
				expect(
					screen.getByTestId("connection-edit-no-access-alert"),
				).toBeInTheDocument();
			});
			expect(
				screen.queryByText(/Create.*Work Tracking System.*Connection/i),
			).not.toBeInTheDocument();
			const backLink = screen.getByRole("link", { name: /back to overview/i });
			expect(backLink).toHaveAttribute("href", "/");
		});

		it("renders no-access alert and hides form in edit mode when user is not SystemAdmin", async () => {
			mockParamsId = "42";
			mockRbacGate = { allowed: false, isLoading: false };
			renderWithContext();
			await waitFor(() => {
				expect(
					screen.getByTestId("connection-edit-no-access-alert"),
				).toBeInTheDocument();
			});
			expect(
				screen.queryByText(/Update.*Work Tracking System.*Connection/i),
			).not.toBeInTheDocument();
		});

		it("renders wizard form and hides alert when user is allowed in create mode", async () => {
			mockRbacGate = { allowed: true, isLoading: false };
			renderWithContext();
			await waitFor(() => {
				expect(
					screen.getByText(/Create.*Work Tracking System.*Connection/i),
				).toBeInTheDocument();
			});
			expect(
				screen.queryByTestId("connection-edit-no-access-alert"),
			).not.toBeInTheDocument();
		});

		it("renders neither alert nor form while RBAC summary is loading", () => {
			mockRbacGate = { allowed: false, isLoading: true };
			renderWithContext();
			expect(
				screen.queryByTestId("connection-edit-no-access-alert"),
			).not.toBeInTheDocument();
			expect(
				screen.queryByText(/Create.*Work Tracking System.*Connection/i),
			).not.toBeInTheDocument();
		});

		it("renders wizard form in PERMISSIVE_SUMMARY case where allowed defaults to true", async () => {
			mockRbacGate = { allowed: true, isLoading: false };
			renderWithContext();
			await waitFor(() => {
				expect(
					screen.getByText(/Create.*Work Tracking System.*Connection/i),
				).toBeInTheDocument();
			});
			expect(
				screen.queryByTestId("connection-edit-no-access-alert"),
			).not.toBeInTheDocument();
		});
	});
});
