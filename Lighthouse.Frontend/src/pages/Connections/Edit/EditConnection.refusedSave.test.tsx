import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router";
import { expect, it, vi } from "vitest";
import { ApiError } from "../../../services/Api/ApiError";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import { createMockConnectionsApi } from "../../../tests/MockApiServiceProvider";
import EditConnectionPage from "./EditConnection";

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));

const password = { key: "Password", isSecret: true, isOptional: false };

const signInMethods = [
	{
		key: "servicenow.basic",
		displayName: "Basic",
		options: [{ ...password, displayName: "Password" }],
	},
];

const givenTheConnectionIsOpened = async (refusal: ApiError) => {
	const connectionsApi = createMockConnectionsApi();
	connectionsApi.getTrackers.mockResolvedValue([
		{
			name: "ServiceNow",
			workTrackingSystem: "ServiceNow",
			options: [],
			availableAuthenticationMethods: signInMethods,
		},
	]);
	connectionsApi.getConnection.mockResolvedValue({
		id: 7,
		name: "Checkout",
		workTrackingSystem: "ServiceNow",
		authenticationMethodKey: "servicenow.basic",
		concurrencyToken: "v1",
		options: [{ ...password, value: "" }],
		availableAuthenticationMethods: signInMethods,
	});
	connectionsApi.checkConnection.mockResolvedValue({ isValid: true });
	connectionsApi.saveConnection.mockRejectedValue(refusal);
	await renderWithTerms(
		<MemoryRouter initialEntries={["/connections/7"]}>
			<Routes>
				<Route path="/connections/:id" element={<EditConnectionPage />} />
			</Routes>
		</MemoryRouter>,
		{},
		{ connectionsApi },
	);
	await screen.findByDisplayValue("Checkout");
	return connectionsApi;
};

it.each([
	[
		"the secret is needed",
		new ApiError(400, "Enter the secret again to save this connection."),
		"Enter the secret again to save this connection.",
	],
	[
		"someone else changed it",
		new ApiError(409, "Changed meanwhile."),
		"This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.",
	],
])(
	"keeps what was typed when a save is refused because %s",
	async (_why, refusal, words) => {
		const connectionsApi = await givenTheConnectionIsOpened(refusal);
		const name = screen.getByLabelText("Connection Name");
		await userEvent.clear(name);
		await userEvent.type(name, "Checkout EU");
		await userEvent.type(screen.getByLabelText("Password"), "made-up");

		await userEvent.click(screen.getByRole("button", { name: "Save" }));

		expect(await screen.findByRole("alert")).toHaveTextContent(words);
		await waitFor(() =>
			expect(screen.getByRole("button", { name: "Save" })).toBeEnabled(),
		);
		expect(connectionsApi.saveConnection).toHaveBeenCalledTimes(1);
		expect(screen.getByLabelText("Connection Name")).toHaveValue("Checkout EU");
		expect(screen.getByLabelText("Password")).toHaveValue("made-up");
	},
);
