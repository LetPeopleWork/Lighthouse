import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { expect, it, vi } from "vitest";
import type { TrackerTemplate } from "../../../models/WorkTracking/TrackerTemplate";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import { createMockConnectionsApi } from "../../../tests/MockApiServiceProvider";
import CreateConnectionWizard from "./CreateConnectionWizard";

const THE_TRACKER = "Kanban as Code (Folder or git)";

const wayInWith = (key: string, displayName: string, field: string) => ({
	key,
	displayName,
	options: [
		{
			key: field,
			displayName: field,
			isSecret: false,
			isOptional: false,
			isAddress: true,
		},
	],
});

const kanbanAsCode: TrackerTemplate = {
	name: THE_TRACKER,
	workTrackingSystem: "KanbanAsCode",
	highestFillablePlace: null,
	options: [],
	availableAuthenticationMethods: [
		wayInWith("kanbanascode.open", "HTTPS, no sign-in", "Repository URL"),
		wayInWith("kanbanascode.folder", "Folder", "Folder"),
	],
};

it("asks for an allowed folder instead of an address, and checks the full path once one is chosen", async () => {
	const user = userEvent.setup();
	const connectionsApi = createMockConnectionsApi();
	connectionsApi.getAllowedCardFolders.mockResolvedValue(["/storage/repos"]);
	const validateConnection = vi.fn().mockResolvedValue({ isValid: true });
	await renderWithTerms(
		<MemoryRouter>
			<CreateConnectionWizard
				trackers={{ status: "ready", trackers: [kanbanAsCode] }}
				validateConnection={validateConnection}
				saveConnection={vi.fn()}
				onDraftDeleted={vi.fn()}
				onCancel={vi.fn()}
			/>
		</MemoryRouter>,
		{},
		{ connectionsApi },
	);
	await user.click(screen.getByRole("button", { name: THE_TRACKER }));
	await user.click(screen.getByRole("combobox", { name: "Access" }));
	await user.click(screen.getByRole("option", { name: "Folder" }));

	const inside = await screen.findByRole("textbox", {
		name: /^Folder inside it/,
	});
	expect(screen.getAllByRole("textbox")).toEqual([inside]);
	expect(screen.getByRole("button", { name: "Next" })).toBeDisabled();

	const allowed = screen.getByRole("combobox", { name: "Allowed folder" });
	await waitFor(() =>
		expect(allowed).not.toHaveAttribute("aria-disabled", "true"),
	);
	await user.click(allowed);
	await user.click(screen.getByRole("option", { name: "/storage/repos" }));
	await user.type(inside, "backlog");
	await user.click(screen.getByRole("button", { name: "Next" }));

	expect(validateConnection).toHaveBeenCalledWith(
		expect.objectContaining({
			authenticationMethodKey: "kanbanascode.folder",
			options: [
				expect.objectContaining({
					key: "Folder",
					value: "/storage/repos/backlog",
				}),
			],
		}),
	);
});
