import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { expect, it } from "vitest";
import type { TrackerTemplate } from "../../../models/WorkTracking/TrackerTemplate";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import { createMockConnectionsApi } from "../../../tests/MockApiServiceProvider";
import AllowedFolders from "./AllowedFolders";

const INPUT = "Full path of a folder, for example /storage/repos";

const tracker = (
	workTrackingSystem: TrackerTemplate["workTrackingSystem"],
): TrackerTemplate => ({
	name: workTrackingSystem,
	workTrackingSystem,
	highestFillablePlace: null,
	options: [],
	availableAuthenticationMethods: [],
});

const renderTheList = async (offered: TrackerTemplate) => {
	const connectionsApi = createMockConnectionsApi();
	connectionsApi.getTrackers.mockResolvedValue([offered]);
	connectionsApi.getAllowedCardFolders.mockResolvedValue([]);
	await renderWithTerms(
		<MemoryRouter>
			<AllowedFolders />
			<p>The rest of the page</p>
		</MemoryRouter>,
		{},
		{ connectionsApi },
	);
	return connectionsApi;
};

it("locks the input while a change is on its way, and says so when it fails without a reason", async () => {
	const connectionsApi = await renderTheList(tracker("KanbanAsCode"));
	let fail: (reason: Error) => void = () => undefined;
	connectionsApi.addAllowedCardFolder.mockReturnValue(
		new Promise((_, reject) => {
			fail = reject;
		}),
	);
	const input = await screen.findByRole("textbox", { name: INPUT });
	expect(screen.queryByRole("alert")).not.toBeInTheDocument();

	await userEvent.setup().type(input, "/storage/repos{Enter}");
	await waitFor(() =>
		expect(screen.getByRole("textbox", { name: INPUT })).toBeDisabled(),
	);
	fail(new Error("offline"));

	expect(await screen.findByRole("alert")).toHaveTextContent(
		"Could not change the allowed folders.",
	);
	expect(screen.getByRole("textbox", { name: INPUT })).toBeEnabled();
});

it("says nothing about folders where only other trackers are offered", async () => {
	const connectionsApi = await renderTheList(tracker("Jira"));

	await waitFor(() =>
		expect(connectionsApi.getAllowedCardFolders).toHaveBeenCalled(),
	);
	await waitFor(() => expect(connectionsApi.getTrackers).toHaveBeenCalled());

	await waitFor(() =>
		expect(screen.queryByTestId("allowed-folders")).not.toBeInTheDocument(),
	);
	expect(screen.getByText("The rest of the page")).toBeInTheDocument();
});
