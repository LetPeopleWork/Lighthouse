import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { WorkTrackingSystemService } from "../../../services/Api/WorkTrackingSystemService";
import {
	createMockApiServiceContext,
	createMockWorkTrackingSystemService,
} from "../../../tests/MockApiServiceProvider";
import EditConnectionPage from "./EditConnection";

vi.mock("react-router", async () => ({
	...(await vi.importActual("react-router")),
	useNavigate: () => vi.fn(),
	useParams: () => ({ id: "7" }),
}));

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

const JiraDcPayments = "Jira DC – Payments";
const JiraDcTreasury = "Jira DC – Treasury";

const asTheServerSendsIt = {
	id: 7,
	name: JiraDcPayments,
	workTrackingSystem: "Jira",
	authenticationMethodKey: "jira.datacenter",
	availableAuthenticationMethods: [
		{
			key: "jira.datacenter",
			displayName: "Jira Data Center",
			options: [],
		},
	],
	options: [],
	additionalFieldDefinitions: [
		{ id: 12, displayName: "Parent Link", reference: "customfield_10014" },
	],
	usedBy: { teams: 4, portfolios: 2 },
	defaults: {
		parentSourcesForPortfolios: [
			{ kind: "AdditionalField", additionalFieldDefinitionId: 12 },
		],
	},
	supportedDefaults: ["parentOverrideForPortfolios"],
};

describe("a save on the connection page, where the defaults are no longer edited", () => {
	it("renaming the connection sends no defaults and asks nothing, so defaults saved on Connection mapping meanwhile are kept", async () => {
		const put = vi.fn(async (_path: string, body: unknown) => ({ data: body }));
		const throughTheRealService = Object.assign(
			new WorkTrackingSystemService(),
			{
				apiService: {
					get: async () => ({ data: [asTheServerSendsIt] }),
					put,
				},
			},
		);
		const server = createMockWorkTrackingSystemService();
		vi.mocked(server.getConfiguredWorkTrackingSystems).mockImplementation(() =>
			throughTheRealService.getConfiguredWorkTrackingSystems(),
		);
		vi.mocked(server.getWorkTrackingSystems).mockResolvedValue([]);
		vi.mocked(server.validateWorkTrackingSystemConnection).mockResolvedValue({
			isValid: true,
		});
		vi.mocked(server.updateWorkTrackingSystemConnection).mockImplementation(
			(saved, choice) =>
				throughTheRealService.updateWorkTrackingSystemConnection(saved, choice),
		);
		render(
			<QueryClientProvider
				client={
					new QueryClient({ defaultOptions: { queries: { retry: false } } })
				}
			>
				<MemoryRouter>
					<ApiServiceContext.Provider
						value={createMockApiServiceContext({
							workTrackingSystemService: server,
						})}
					>
						<EditConnectionPage />
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</QueryClientProvider>,
		);

		fireEvent.change(await screen.findByDisplayValue(JiraDcPayments), {
			target: { value: JiraDcTreasury },
		});
		fireEvent.click(screen.getByRole("button", { name: "Save" }));

		await waitFor(() => expect(put).toHaveBeenCalledTimes(1));
		const sent = JSON.parse(JSON.stringify(put.mock.calls[0][1]));
		expect(sent.name).toBe(JiraDcTreasury);
		expect(sent).not.toHaveProperty("defaults");
		expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
	});
});
