import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import LevelRow from "./LevelRow";

const words = {
	unitSingular: "Squad",
	unitPlural: "Squads",
	itemSingular: "Task",
	itemPlural: "Tasks",
};

const chipOf = (type: string) => {
	const chip = screen.getByText(type).closest(".MuiChip-root");
	if (!(chip instanceof HTMLElement)) {
		throw new Error(
			`WHAT: no chip for ${type}. HOW: show each type as a chip.`,
		);
	}
	return chip;
};

describe("LevelRow", () => {
	afterEach(() => cleanup());

	it("names the level, warns on a type that sits on both levels and leaves the others plain", () => {
		render(
			<LevelRow
				level={{
					level: 1,
					unitCount: 0,
					types: [
						{ name: "Epic", onBothLevels: true },
						{ name: "Story", onBothLevels: false },
					],
				}}
				words={words as never}
				onAdd={vi.fn()}
				onRemove={vi.fn()}
			/>,
		);

		expect(screen.getByText("Squad level")).toBeInTheDocument();
		expect(chipOf("Epic")).toHaveClass("MuiChip-colorWarning");
		expect(chipOf("Epic").querySelector("svg")).not.toBeNull();
		expect(chipOf("Story")).toHaveClass("MuiChip-colorDefault");
	});

	it("asks to add a type and to remove the one whose delete icon was clicked", async () => {
		const onAdd = vi.fn();
		const onRemove = vi.fn();
		render(
			<LevelRow
				level={{
					level: 1,
					unitCount: 0,
					types: [{ name: "Story", onBothLevels: false }],
				}}
				words={words as never}
				onAdd={onAdd}
				onRemove={onRemove}
			/>,
		);

		await userEvent.click(screen.getByRole("button", { name: "+ Add type" }));
		await userEvent.click(chipOf("Story").querySelector("svg") as Element);

		expect(onAdd).toHaveBeenCalledTimes(1);
		expect(onRemove).toHaveBeenCalledWith("Story");
	});
});
