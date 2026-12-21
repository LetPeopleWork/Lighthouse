import { act, fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { COULD_NOT_SAVE } from "../../../components/Common/ConnectionMapping/couldNotSave";
import type { ILevel } from "../../../models/Levels/Level";
import RemoveLevelDialog from "./RemoveLevelDialog";

const initiatives: ILevel = {
	level: 2,
	ordinal: 2,
	unitSingular: "Initiative",
	unitPlural: "Initiatives",
	itemSingular: "Feature",
	itemPlural: "Features",
	unitCount: 0,
};

const removeButton = () => screen.getByRole("button", { name: "Remove" });

/** The dialog keeps the admin informed while a removal is on its way, and stays open when it fails. */
describe("RemoveLevelDialog", () => {
	it("shows no failure on opening, holds Remove while the removal is on its way, and closes once it is done", async () => {
		let finishTheRemoval: () => void = () => {};
		const onRemove = vi.fn(
			() =>
				new Promise<void>((resolve) => {
					finishTheRemoval = resolve;
				}),
		);
		const onClose = vi.fn();
		render(
			<RemoveLevelDialog
				level={initiatives}
				levels={[
					{
						level: 1,
						ordinal: 1,
						unitSingular: "Squad",
						unitPlural: "Squads",
						itemSingular: "Task",
						itemPlural: "Tasks",
					},
				]}
				onRemove={onRemove}
				onClose={onClose}
			/>,
		);
		expect(screen.queryByText(COULD_NOT_SAVE)).not.toBeInTheDocument();

		fireEvent.click(removeButton());

		expect(removeButton()).toBeDisabled();
		expect(onClose).not.toHaveBeenCalled();
		await act(async () => finishTheRemoval());
		expect(onClose).toHaveBeenCalledTimes(1);
	});

	it("shows the failure once a removal fails, lets it be tried again, and hides the failure while the retry is on its way", async () => {
		const onRemove = vi
			.fn<() => Promise<void>>()
			.mockRejectedValueOnce(new Error("offline"))
			.mockReturnValueOnce(new Promise<void>(() => {}));
		const onClose = vi.fn();
		render(
			<RemoveLevelDialog
				level={initiatives}
				levels={[
					{
						level: 1,
						ordinal: 1,
						unitSingular: "Squad",
						unitPlural: "Squads",
						itemSingular: "Task",
						itemPlural: "Tasks",
					},
				]}
				onRemove={onRemove}
				onClose={onClose}
			/>,
		);

		fireEvent.click(removeButton());

		expect(await screen.findByText(COULD_NOT_SAVE)).toBeInTheDocument();
		expect(removeButton()).toBeEnabled();
		expect(onClose).not.toHaveBeenCalled();
		fireEvent.click(removeButton());
		expect(screen.queryByText(COULD_NOT_SAVE)).not.toBeInTheDocument();
	});
});
