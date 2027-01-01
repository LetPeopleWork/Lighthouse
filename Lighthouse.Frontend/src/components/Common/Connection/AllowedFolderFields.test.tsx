import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { MemoryRouter } from "react-router";
import { expect, it, vi } from "vitest";
import { connectionsTabPath } from "../../../models/Settings/settingsAreas";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import AllowedFolderFields from "./AllowedFolderFields";

const NONE_YET = "No folder is allowed yet.";
const NO_LONGER = "This folder is no longer allowed.";
const NOT_LOADED = "Could not load the allowed folders.";

const Form = ({
	stored,
	onPathChange,
}: {
	readonly stored: string;
	readonly onPathChange: (path: string) => void;
}) => {
	const [path, setPath] = useState(stored);
	return (
		<AllowedFolderFields
			path={path}
			onPathChange={(changed) => {
				setPath(changed);
				onPathChange(changed);
			}}
		/>
	);
};

const renderFields = (stored: string, theList: () => Promise<string[]>) => {
	const connectionsApi = createMockConnectionsApi();
	connectionsApi.getAllowedCardFolders.mockImplementation(theList);
	const onPathChange = vi.fn<(path: string) => void>();
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({ connectionsApi })}
		>
			<MemoryRouter>
				<Form stored={stored} onPathChange={onPathChange} />
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
	return { user: userEvent.setup(), onPathChange };
};

const allowedFolder = () =>
	screen.findByRole("combobox", { name: "Allowed folder" });

const theOpenChoice = async () => {
	const choice = await allowedFolder();
	await waitFor(() =>
		expect(choice).not.toHaveAttribute("aria-disabled", "true"),
	);
	return choice;
};

const thenTheSettingsAreLinked = () =>
	expect(
		screen.getByRole("link", { name: "Manage allowed folders" }),
	).toHaveAttribute("href", connectionsTabPath());

it("makes one path of the chosen allowed folder and what is typed behind it", async () => {
	const { user, onPathChange } = renderFields("", async () => [
		"/storage/repos",
		"/storage/other/cards",
	]);

	await user.click(await theOpenChoice());
	await user.click(screen.getByRole("option", { name: "/storage/repos" }));
	expect(onPathChange).toHaveBeenLastCalledWith("/storage/repos");
	await user.type(
		screen.getByRole("textbox", { name: /^Folder inside it/ }),
		"team/backlog",
	);

	expect(onPathChange).toHaveBeenLastCalledWith("/storage/repos/team/backlog");
	thenTheSettingsAreLinked();
});

it("stays with the chosen allowed folder while the typed path passes another one", async () => {
	const { user, onPathChange } = renderFields("", async () => [
		"/storage",
		"/storage/repos",
	]);

	await user.click(await theOpenChoice());
	await user.click(screen.getByRole("option", { name: "/storage" }));
	await user.type(
		screen.getByRole("textbox", { name: /^Folder inside it/ }),
		"repositories",
	);

	expect(onPathChange).toHaveBeenLastCalledWith("/storage/repositories");
	expect(await allowedFolder()).toHaveTextContent(/^\/storage$/);
});

it("locks the choice while the list is on its way, and judges nothing before it is there", async () => {
	let answer: (folders: string[]) => void = () => undefined;
	renderFields(
		"/storage/repos/backlog",
		() =>
			new Promise((resolve) => {
				answer = resolve;
			}),
	);

	expect(await allowedFolder()).toHaveAttribute("aria-disabled", "true");
	expect(screen.getByRole("progressbar")).toBeInTheDocument();
	expect(screen.queryByText(NO_LONGER)).not.toBeInTheDocument();
	expect(screen.queryByText(NONE_YET)).not.toBeInTheDocument();

	answer(["/storage/repos"]);

	expect(await theOpenChoice()).toHaveTextContent("/storage/repos");
	expect(screen.queryByRole("progressbar")).not.toBeInTheDocument();
});

it("says that the list could not be loaded, and Retry asks again", async () => {
	const theList = vi
		.fn<() => Promise<string[]>>()
		.mockRejectedValueOnce(new Error("offline"))
		.mockResolvedValue(["/storage/repos"]);
	const { user } = renderFields("/storage/repos", theList);

	expect(await screen.findByText(NOT_LOADED)).toBeInTheDocument();
	expect(screen.queryByText(NO_LONGER)).not.toBeInTheDocument();
	expect(screen.queryByText(NONE_YET)).not.toBeInTheDocument();
	await user.click(screen.getByRole("button", { name: "Retry" }));

	expect(await theOpenChoice()).toHaveTextContent("/storage/repos");
	expect(screen.queryByText(NOT_LOADED)).not.toBeInTheDocument();
});

it("leads to the settings while no folder is allowed", async () => {
	renderFields("", async () => []);

	expect(await screen.findByText(NONE_YET)).toBeInTheDocument();
	thenTheSettingsAreLinked();
});

it("keeps showing a stored folder that is no longer allowed, until another one is chosen", async () => {
	const { user } = renderFields("/mnt/old/backlog", async () => [
		"/storage/repos",
	]);

	expect(await screen.findByText(NO_LONGER)).toBeInTheDocument();
	const inFields = screen
		.queryAllByRole<HTMLInputElement>("textbox")
		.map(({ value }) => value);
	expect([document.body.textContent, ...inFields].join(" ")).toContain(
		"/mnt/old/backlog",
	);

	await user.click(await theOpenChoice());
	await user.click(screen.getByRole("option", { name: "/storage/repos" }));

	expect(screen.queryByText(NO_LONGER)).not.toBeInTheDocument();
});
