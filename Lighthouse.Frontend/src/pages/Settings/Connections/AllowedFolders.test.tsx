import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { expect, it, vi } from "vitest";
import type { TrackerTemplate } from "../../../models/WorkTracking/TrackerTemplate";
import { ApiError } from "../../../services/Api/ApiError";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import { createMockConnectionsApi } from "../../../tests/MockApiServiceProvider";
import ConnectionsSettings from "./ConnectionsSettings";

const HEADING = "Folders Lighthouse may read";
const INPUT = "Full path of a folder, for example /storage/repos";
const NOT_LOADED = "Could not load the allowed folders.";

const kanbanAsCode: TrackerTemplate = {
	name: "Kanban as Code (Folder or git)",
	workTrackingSystem: "KanbanAsCode",
	highestFillablePlace: null,
	options: [],
	availableAuthenticationMethods: [],
};

const renderTheTab = async ({
	offered = [kanbanAsCode],
	theList,
}: {
	offered?: TrackerTemplate[];
	theList: () => Promise<string[]>;
}) => {
	const connectionsApi = createMockConnectionsApi();
	connectionsApi.getTrackers.mockResolvedValue(offered);
	connectionsApi.getAllowedCardFolders.mockImplementation(theList);
	await renderWithTerms(
		<MemoryRouter>
			<ConnectionsSettings />
		</MemoryRouter>,
		{},
		{ connectionsApi },
	);
	return { connectionsApi, user: userEvent.setup() };
};

const theInput = () => screen.findByRole("textbox", { name: INPUT });

it("says what an entry allows, and shows the list as the server answers it after a new entry", async () => {
	const { connectionsApi, user } = await renderTheTab({
		theList: async () => ["/storage/repos"],
	});
	connectionsApi.addAllowedCardFolder.mockResolvedValue([
		"/storage/repos",
		"/storage/other/cards",
	]);
	expect(
		await screen.findByRole("heading", { name: HEADING }),
	).toBeInTheDocument();
	expect(
		screen.getByText("Each entry allows the folder and everything below it."),
	).toBeInTheDocument();
	expect(await screen.findByText("/storage/repos")).toBeInTheDocument();

	await user.type(await theInput(), "/storage/other/cards/{Enter}");

	expect(await screen.findByText("/storage/other/cards")).toBeInTheDocument();
	expect(connectionsApi.addAllowedCardFolder.mock.calls).toEqual([
		["/storage/other/cards/"],
	]);
});

it("shows why an entry was refused, until the next one is accepted", async () => {
	const refusal =
		"There is no folder '/storage/reops'. If Lighthouse runs in Docker, enter the path inside the container.";
	const { connectionsApi, user } = await renderTheTab({
		theList: async () => ["/storage/other"],
	});
	connectionsApi.addAllowedCardFolder
		.mockRejectedValueOnce(new ApiError(409, refusal))
		.mockResolvedValue(["/storage/other", "/storage/repos"]);

	await user.type(await theInput(), "/storage/reops{Enter}");
	expect(await screen.findByText(refusal)).toBeInTheDocument();
	expect(screen.getByText("/storage/other")).toBeInTheDocument();

	await user.type(await theInput(), "/storage/repos{Enter}");
	expect(await screen.findByText("/storage/repos")).toBeInTheDocument();
	expect(screen.queryByText(refusal)).not.toBeInTheDocument();
});

it("removes an entry without a question", async () => {
	const { connectionsApi, user } = await renderTheTab({
		theList: async () => ["/storage/repos"],
	});
	connectionsApi.removeAllowedCardFolder.mockResolvedValue([]);
	await screen.findByText("/storage/repos");

	await user.click(screen.getByTestId("CancelIcon"));

	await waitFor(() =>
		expect(screen.queryByText("/storage/repos")).not.toBeInTheDocument(),
	);
	expect(connectionsApi.removeAllowedCardFolder.mock.calls).toEqual([
		["/storage/repos"],
	]);
	expect(await theInput()).toBeInTheDocument();
});

it("shows that the list is on its way instead of an empty one", async () => {
	await renderTheTab({ theList: () => new Promise(() => undefined) });

	await screen.findByRole("heading", { name: HEADING });
	await screen.findByTestId("no-connections-alert");
	expect(screen.getByRole("progressbar")).toBeInTheDocument();
	expect(
		screen.queryByRole("textbox", { name: INPUT }),
	).not.toBeInTheDocument();
});

it("says that the list could not be loaded, and Retry asks again", async () => {
	const theList = vi
		.fn<() => Promise<string[]>>()
		.mockRejectedValueOnce(new Error("offline"))
		.mockResolvedValue(["/storage/repos"]);
	const { user } = await renderTheTab({ theList });

	expect(await screen.findByText(NOT_LOADED)).toBeInTheDocument();
	expect(
		screen.queryByRole("textbox", { name: INPUT }),
	).not.toBeInTheDocument();
	await user.click(screen.getByRole("button", { name: "Retry" }));

	expect(await screen.findByText("/storage/repos")).toBeInTheDocument();
	expect(screen.queryByText(NOT_LOADED)).not.toBeInTheDocument();
});

it("still shows the entries while the tracker is not offered", async () => {
	await renderTheTab({
		offered: [],
		theList: async () => ["/storage/repos"],
	});

	expect(await screen.findByText("/storage/repos")).toBeInTheDocument();
});

it.each([
	{ when: "there is no entry", theList: async () => [] },
	{
		when: "the list cannot be loaded",
		theList: () => Promise.reject(new Error("offline")),
	},
])(
	"says nothing about folders while the tracker is not offered and $when",
	async ({ theList }) => {
		const { connectionsApi } = await renderTheTab({ offered: [], theList });

		await waitFor(() =>
			expect(connectionsApi.getAllowedCardFolders).toHaveBeenCalled(),
		);
		await screen.findByTestId("no-connections-alert");

		expect(screen.queryByText(HEADING)).not.toBeInTheDocument();
		expect(screen.queryByText(NOT_LOADED)).not.toBeInTheDocument();
	},
);
