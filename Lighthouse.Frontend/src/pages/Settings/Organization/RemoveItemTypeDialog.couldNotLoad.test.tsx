import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
import { expect, it, vi } from "vitest";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import RemoveItemTypeDialog from "./RemoveItemTypeDialog";

// Stands in for the server at the last step before the network, so the question and the reading of the answer are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

it("says the units that read the type could not be loaded, and lets nobody remove it until they are shown", async () => {
	let readable = false;
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => ({
		status: 200,
		statusText: "",
		headers: { "content-type": "application/json" },
		config,
		data: JSON.stringify(
			readable
				? {
						data: {
							mappingReaders: [{ level: 1, number: 11, name: "Falcon" }],
						},
					}
				: { errors: [{ message: "Unexpected Execution Error" }] },
		),
	}));
	vi.spyOn(console, "error").mockImplementation(() => {});
	const user = userEvent.setup();
	renderWithQueryClient(
		<RemoveItemTypeDialog
			connectionId={4}
			level={1}
			type="Story"
			unitSingular="Squad"
			unitPlural="Squads"
			onRemove={vi.fn()}
			onClose={vi.fn()}
		/>,
	);

	await screen.findByText("The Squads that read it couldn't be loaded.");
	expect(screen.queryByText("Could not save. Try again.")).toBeNull();
	expect(screen.queryByRole("progressbar")).toBeNull();
	expect(screen.getByRole("button", { name: "Remove" })).toBeDisabled();

	readable = true;
	await user.click(screen.getByRole("button", { name: "Retry" }));

	expect(await screen.findByText("Falcon")).toBeInTheDocument();
	expect(screen.getByRole("button", { name: "Remove" })).toBeEnabled();
	expect(
		screen.queryByText("The Squads that read it couldn't be loaded."),
	).toBeNull();
});
