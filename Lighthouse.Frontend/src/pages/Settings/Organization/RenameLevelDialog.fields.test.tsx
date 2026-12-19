import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import RenameLevelDialog from "./RenameLevelDialog";

const levelOne = {
	level: 1 as const,
	ordinal: 1,
	unitSingular: "Team",
	unitPlural: "Teams",
	itemSingular: "Work Item",
	itemPlural: "Work Items",
};

const COULD_NOT_SAVE = "Could not save. Try again.";

/** The dialog on its own: what each field is called, and what it shows while a save is on its way. */
describe("RenameLevelDialog", () => {
	it("names each of the four fields, shows no failure before a save, and lets the names it opened with be saved at once", () => {
		render(
			<RenameLevelDialog level={levelOne} onSave={vi.fn()} onClose={vi.fn()} />,
		);

		expect(
			screen.getByRole("textbox", { name: "Name (singular)" }),
		).toHaveValue("Team");
		expect(screen.getByRole("textbox", { name: "Name (plural)" })).toHaveValue(
			"Teams",
		);
		expect(
			screen.getByRole("textbox", { name: "Item name (singular)" }),
		).toHaveValue("Work Item");
		expect(
			screen.getByRole("textbox", { name: "Item name (plural)" }),
		).toHaveValue("Work Items");
		expect(screen.getByRole("button", { name: "Save" })).toBeEnabled();
		expect(screen.queryByText(COULD_NOT_SAVE)).toBeNull();
	});

	it("shows no failure while a save is on its way, and the failure once it is refused", async () => {
		let refuseTheSave: (reason: Error) => void = () => {};
		const onSave = vi.fn(
			() =>
				new Promise<void>((_, reject) => {
					refuseTheSave = reject;
				}),
		);
		render(
			<RenameLevelDialog level={levelOne} onSave={onSave} onClose={vi.fn()} />,
		);

		await userEvent.click(screen.getByRole("button", { name: "Save" }));

		expect(screen.getByRole("button", { name: "Save" })).toBeDisabled();
		expect(screen.queryByText(COULD_NOT_SAVE)).toBeNull();

		refuseTheSave(new Error("refused"));

		expect(await screen.findByText(COULD_NOT_SAVE)).toBeInTheDocument();
	});
});
