import { fireEvent, screen, waitFor } from "@testing-library/react";
import axios, { type AxiosInstance } from "axios";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { WorkTrackingSystemService } from "../../../services/Api/WorkTrackingSystemService";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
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

const theConnection = {
	id: 7,
	name: "Jira prod",
	workTrackingSystem: "Jira",
	authenticationMethodKey: "jira.cloud",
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
	options: [{ key: "ApiToken", value: "", isSecret: true, isOptional: false }],
	additionalFieldDefinitions: [
		{ id: 11, displayName: "Story Points", reference: "customfield_10016" },
	],
	writeBackMappingDefinitions: [],
	usedBy: { teams: 4, portfolios: 2 },
};

describe("The connection page, now that Additional Fields are edited on Connection mapping", () => {
	afterEach(() => {
		vi.restoreAllMocks();
	});

	it("shows no Additional Fields and saves the connection without sending the list, so a save changes none", async () => {
		const put = vi.fn((_url: string, body: unknown) =>
			Promise.resolve({ data: body }),
		);
		const post = vi.fn((_url: string, _body: unknown) =>
			Promise.resolve({ data: { isValid: true } }),
		);
		vi.spyOn(axios, "create").mockReturnValue({
			get: vi.fn(() => Promise.resolve({ data: [theConnection] })),
			put,
			post,
		} as unknown as AxiosInstance);
		renderWithQueryClient(
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					workTrackingSystemService: new WorkTrackingSystemService(),
				})}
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
		expect(put).toHaveBeenCalledTimes(1);
		expect(put.mock.calls[0][1]).not.toHaveProperty(
			"additionalFieldDefinitions",
		);
		expect(post.mock.calls[0][1]).toHaveProperty(
			"additionalFieldDefinitions",
			theConnection.additionalFieldDefinitions,
		);
		expect(reportUsage).not.toHaveBeenCalled();
	});
});
