import { fireEvent, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import EditConnectionPage from "./EditConnection";

const { mockNavigate, reportUsage } = vi.hoisted(() => ({
	mockNavigate: vi.fn(),
	reportUsage: vi.fn(),
}));

vi.mock("react-router", async () => ({
	...(await vi.importActual("react-router")),
	useNavigate: () => mockNavigate,
	useParams: () => ({ id: "7" }),
}));
vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
		canCreatePortfolio: true,
		canCreateTeam: true,
		createPortfolioTooltip: "",
		createTeamTooltip: "",
	}),
}));
vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => reportUsage,
}));

const theTracker = {
	name: "New Jira Connection",
	workTrackingSystem: "Jira" as const,
	availableAuthenticationMethods: [
		{
			key: "jira.cloud",
			displayName: "Jira Cloud",
			options: [
				{
					key: "ApiToken",
					displayName: "API Token",
					isSecret: true,
					isOptional: false,
				},
			],
		},
	],
	options: [],
};

const theConnection = {
	id: 7,
	name: "Jira prod",
	workTrackingSystem: "Jira" as const,
	authenticationMethodKey: "jira.cloud",
	concurrencyToken: "v1",
	availableAuthenticationMethods: theTracker.availableAuthenticationMethods,
	options: [{ key: "ApiToken", value: "", isSecret: true, isOptional: false }],
	additionalFieldDefinitions: [
		{ id: 11, displayName: "Story Points", reference: "customfield_10016" },
	],
};

describe("The connection page, now that Additional Fields are edited on Connection mapping", () => {
	afterEach(() => {
		vi.restoreAllMocks();
	});

	it("shows no Additional Fields and saves the connection without sending the list, so a save changes none", async () => {
		const connectionsApi = createMockConnectionsApi();
		connectionsApi.getTrackers.mockResolvedValue([theTracker]);
		connectionsApi.getConnection.mockResolvedValue(theConnection);
		connectionsApi.checkConnection.mockResolvedValue({ isValid: true });
		connectionsApi.saveConnection.mockResolvedValue({
			id: 7,
			concurrencyToken: "v2",
		});
		renderWithQueryClient(
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({ connectionsApi })}
			>
				<MemoryRouter>
					<EditConnectionPage />
				</MemoryRouter>
			</ApiServiceContext.Provider>,
		);
		await screen.findByDisplayValue("Jira prod");

		expect(screen.queryByText("Additional Fields")).not.toBeInTheDocument();
		expect(screen.queryByText("Story Points")).not.toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: "Add Field" }),
		).not.toBeInTheDocument();

		fireEvent.click(screen.getByRole("button", { name: /^Save$/ }));
		await waitFor(() =>
			expect(mockNavigate).toHaveBeenCalledWith("/settings/system/connections"),
		);

		expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
		expect(connectionsApi.saveConnection).toHaveBeenCalledTimes(1);
		expect(connectionsApi.saveConnection.mock.calls[0][0]).not.toHaveProperty(
			"additionalFieldDefinitions",
		);
		expect(reportUsage).not.toHaveBeenCalled();
	});
});
