import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { MemoryRouter } from "react-router";
import { expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import AllowedFolderFields from "./AllowedFolderFields";

const theChoiceFor = async (path: string) => {
	const connectionsApi = createMockConnectionsApi();
	connectionsApi.getAllowedCardFolders.mockResolvedValue(["/storage/repos"]);
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({ connectionsApi })}
		>
			<MemoryRouter>
				<AllowedFolderFields path={path} onPathChange={vi.fn()} />
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
	const choice = await screen.findByRole("combobox", {
		name: "Allowed folder",
	});
	await waitFor(() =>
		expect(choice).not.toHaveAttribute("aria-disabled", "true"),
	);
	return choice;
};

it.each([
	{
		stored: "a folder that is no longer allowed",
		path: "/mnt/old",
		marked: true,
		offered: ["/mnt/old", "/storage/repos"],
	},
	{
		stored: "an allowed folder",
		path: "/storage/repos",
		marked: false,
		offered: ["/storage/repos"],
	},
	{
		stored: "no folder yet",
		path: "",
		marked: false,
		offered: ["/storage/repos"],
	},
])(
	"marks the choice as wrong: $marked, and offers $offered, for $stored",
	async ({ path, marked, offered }) => {
		const choice = await theChoiceFor(path);

		expect(choice.getAttribute("aria-invalid") === "true").toBe(marked);
		expect(screen.queryByText("No folder is allowed yet.")).toBeNull();
		await userEvent.setup().click(choice);
		expect(
			screen.getAllByRole("option").map((option) => option.textContent),
		).toEqual(offered);
	},
);

it("shows the folder of a form that is filled anew, not the one chosen before", async () => {
	const connectionsApi = createMockConnectionsApi();
	connectionsApi.getAllowedCardFolders.mockResolvedValue([
		"/storage/repos",
		"/storage/other",
	]);
	const AForm = () => {
		const [path, setPath] = useState("");
		return (
			<MemoryRouter>
				<AllowedFolderFields path={path} onPathChange={setPath} />
				<button type="button" onClick={() => setPath("/storage/other/cards")}>
					Fill anew
				</button>
			</MemoryRouter>
		);
	};
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({ connectionsApi })}
		>
			<AForm />
		</ApiServiceContext.Provider>,
	);
	const user = userEvent.setup();
	const choice = await screen.findByRole("combobox", {
		name: "Allowed folder",
	});
	await waitFor(() =>
		expect(choice).not.toHaveAttribute("aria-disabled", "true"),
	);
	await user.click(choice);
	await user.click(screen.getByRole("option", { name: "/storage/repos" }));

	await user.click(screen.getByRole("button", { name: "Fill anew" }));

	expect(choice).toHaveTextContent(/^\/storage\/other$/);
	expect(
		screen.getByRole("textbox", { name: /^Folder inside it/ }),
	).toHaveValue("cards");
});
