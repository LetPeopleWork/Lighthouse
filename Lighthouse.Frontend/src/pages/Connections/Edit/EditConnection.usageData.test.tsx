import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router";
import { expect, it, vi } from "vitest";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import { createMockConnectionsApi } from "../../../tests/MockApiServiceProvider";
import EditConnectionPage from "./EditConnection";

const reportUsage = vi.hoisted(() => vi.fn());

vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => reportUsage,
}));

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));

it("reports the tracker of a new connection, and nothing else about it", async () => {
	const connectionsApi = createMockConnectionsApi();
	connectionsApi.getTrackers.mockResolvedValue([
		{
			name: "New Linear Connection",
			workTrackingSystem: "Linear",
			options: [],
			availableAuthenticationMethods: [
				{ key: "linear.apikey", displayName: "API Key", options: [] },
			],
		},
	]);
	connectionsApi.checkConnection.mockResolvedValue({ isValid: true });
	connectionsApi.saveConnection.mockResolvedValue({
		id: 9,
		concurrencyToken: "v1",
	});
	await renderWithTerms(
		<MemoryRouter initialEntries={["/connections/new"]}>
			<Routes>
				<Route path="/connections/new" element={<EditConnectionPage />} />
				<Route path="*" element={<p>The list</p>} />
			</Routes>
		</MemoryRouter>,
		{},
		{ connectionsApi },
	);

	await userEvent.click(
		await screen.findByRole("button", { name: "New Linear Connection" }),
	);
	await userEvent.click(screen.getByRole("button", { name: "Next" }));
	await userEvent.click(await screen.findByRole("button", { name: "Create" }));

	await waitFor(() => expect(screen.getByText("The list")).toBeVisible());
	expect(reportUsage.mock.calls).toEqual([
		[
			{
				name: UsageDataEventName.WorkTrackingSystemConnected,
				workTrackingSystem: "Linear",
			},
		],
	]);
});
