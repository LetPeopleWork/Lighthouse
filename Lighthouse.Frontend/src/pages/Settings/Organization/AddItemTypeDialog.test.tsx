import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import AddItemTypeDialog from "./AddItemTypeDialog";

const openTheDialog = (onAdd: (type: string) => Promise<void>) => {
	const onClose = vi.fn();
	render(
		<AddItemTypeDialog
			unitSingular="Squad"
			unitPlural="Squads"
			unitCount={3}
			listed={["Story", "Bug"]}
			onAdd={onAdd}
			onClose={onClose}
		/>,
	);
	return { onClose };
};

const theTypeField = () => screen.getByRole("textbox", { name: "Type" });

const theAddButton = () => screen.getByRole("button", { name: "Add" });

const type = (name: string) =>
	fireEvent.change(theTypeField(), { target: { value: name } });

describe("AddItemTypeDialog", () => {
	it("asks for a name without calling the empty field an error, and adds nothing until one is given", () => {
		const onAdd = vi.fn();
		openTheDialog(onAdd);

		expect(
			screen.getByRole("heading", { name: "Add a type to the Squad level" }),
		).toBeInTheDocument();
		expect(screen.getByText("Needs a name")).toBeInTheDocument();
		expect(theTypeField()).not.toHaveAttribute("aria-invalid", "true");
		expect(theAddButton()).toBeDisabled();
		expect(
			screen.queryByText("Could not save. Try again."),
		).not.toBeInTheDocument();

		type("   ");

		expect(screen.getByText("Needs a name")).toBeInTheDocument();
		expect(theTypeField()).toHaveAttribute("aria-invalid", "true");
		expect(theAddButton()).toBeDisabled();
	});

	it("refuses a type the level lists in another case, naming it as the level spells it", () => {
		openTheDialog(vi.fn());

		type("bug");

		expect(
			screen.getByText("Bug is already on this level."),
		).toBeInTheDocument();
		expect(theTypeField()).toHaveAttribute("aria-invalid", "true");
		expect(theAddButton()).toBeDisabled();
	});

	it("adds the trimmed name, holds the button while it saves and closes once it is added", async () => {
		let finishTheAdd = () => {};
		const onAdd = vi.fn(
			() =>
				new Promise<void>((resolve) => {
					finishTheAdd = resolve;
				}),
		);
		const { onClose } = openTheDialog(onAdd);

		type("  Task ");
		expect(theTypeField()).not.toHaveAttribute("aria-invalid", "true");
		expect(screen.queryByText("Needs a name")).not.toBeInTheDocument();
		fireEvent.click(theAddButton());

		expect(onAdd).toHaveBeenCalledWith("Task");
		await waitFor(() => expect(theAddButton()).toBeDisabled());
		expect(onClose).not.toHaveBeenCalled();
		finishTheAdd();
		await waitFor(() => expect(onClose).toHaveBeenCalledTimes(1));
	});

	it("keeps the dialog open and says so when the add fails, and lets it be tried again", async () => {
		const onAdd = vi
			.fn()
			.mockRejectedValueOnce(new Error("refused"))
			.mockResolvedValueOnce(undefined);
		const { onClose } = openTheDialog(onAdd);

		type("Task");
		fireEvent.click(theAddButton());

		expect(
			await screen.findByText("Could not save. Try again."),
		).toBeInTheDocument();
		expect(onClose).not.toHaveBeenCalled();
		await waitFor(() => expect(theAddButton()).toBeEnabled());

		fireEvent.click(theAddButton());

		await waitFor(() => expect(onClose).toHaveBeenCalledTimes(1));
		expect(
			screen.queryByText("Could not save. Try again."),
		).not.toBeInTheDocument();
	});
});
