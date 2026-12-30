import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { MemoryRouter } from "react-router";
import { expect, it, vi } from "vitest";
import { ConnectionsApi } from "../../../modules/connections/ConnectionsApi";
import EditConnectionPage from "../../../pages/Connections/Edit/EditConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { WorkTrackingSystemService } from "../../../services/Api/WorkTrackingSystemService";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";

// Stands in for the server at the last step before the network, so the question and the handling of a failure are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

const theTrackers = {
	data: {
		trackers: [
			{
				tracker: "JIRA",
				name: "New Jira Connection",
				highestPlace: null,
				signInMethods: [],
				options: [],
			},
		],
	},
};

const FIRST_STEP = "Select the type of work tracking system to connect:";
const FORM_FAILED = "The connection form couldn't be loaded.";

it("says that the form could not be loaded instead of offering no tracker at all, and Retry reads the trackers again", async () => {
	server.mockRejectedValue(new AxiosError("Network Error", "ERR_NETWORK"));
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				connectionsApi: new ConnectionsApi(),
				workTrackingSystemService: new WorkTrackingSystemService(),
			})}
		>
			<MemoryRouter>
				<EditConnectionPage />
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
	await screen.findByText(FORM_FAILED);
	expect(screen.queryByText(FIRST_STEP)).not.toBeInTheDocument();

	server.mockImplementation(async (config: InternalAxiosRequestConfig) => ({
		data: JSON.stringify(theTrackers),
		status: 200,
		statusText: "",
		headers: { "content-type": "application/json" },
		config,
	}));
	await userEvent.click(screen.getByRole("button", { name: "Retry" }));

	expect(
		await screen.findByRole("button", { name: "New Jira Connection" }),
	).toBeEnabled();
	expect(screen.queryByText(FORM_FAILED)).not.toBeInTheDocument();
});
