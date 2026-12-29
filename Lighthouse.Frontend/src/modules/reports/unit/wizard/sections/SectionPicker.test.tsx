import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import SectionPicker from "./SectionPicker";

/** The picker on its own: what is heard while it is open, and where the keyboard goes after each addition. */

const OFFERED = [
	{ key: "spread", name: "Spread", category: "Speed" },
	{ key: "load", name: "Load per Day", category: "Load" },
	{ key: "old", name: "Old", category: "Speed", notAddableBecause: "Gone" },
	{ key: "history", name: "History", category: "Speed" },
];

const renderThePicker = (mayRepeat: boolean) => {
	const onClose = vi.fn();
	render(
		<SectionPicker
			offered={OFFERED}
			keysInReport={[]}
			mayRepeat={mayRepeat}
			onAdd={vi.fn()}
			onClose={onClose}
		/>,
	);
	return { user: userEvent.setup(), onClose };
};

const add = (name: string) =>
	screen.getByRole("button", { name: `Add ${name}` });

describe("the picker of sections", () => {
	it("says inside the dialog what was added, anew for the same section again, and closes on Escape", async () => {
		const { user, onClose } = renderThePicker(true);
		const said = within(
			screen.getByRole("dialog", { name: "Add sections" }),
		).getByRole("status");

		await user.click(add("Spread"));
		expect(said).toHaveTextContent("Spread added");
		const saidFirst = said.firstChild;

		await user.click(add("Spread"));
		expect(said).toHaveTextContent("Spread added");
		expect(said.firstChild).not.toBe(saidFirst);
		expect(add("Spread")).toHaveFocus();

		await user.keyboard("{Escape}");
		expect(onClose).toHaveBeenCalledTimes(1);
	});

	it("goes on to the next section that can be added as they are listed, then to the next group", async () => {
		const { user } = renderThePicker(false);

		await user.click(add("Spread"));
		expect(add("History")).toHaveFocus();

		await user.click(add("History"));
		expect(add("Load per Day")).toHaveFocus();
	});
});
