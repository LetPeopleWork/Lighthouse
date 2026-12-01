import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import RemoveLevelButton from "./RemoveLevelButton";

const initiatives: ILevel = {
	level: "Portfolio",
	ordinal: 2,
	unitSingular: "Initiative",
	unitPlural: "Initiatives",
	itemSingular: "Feature",
	itemPlural: "Features",
};

// The tooltip opens after a short delay; a fake clock moves past it at once.
const pastTheTooltipDelay = () =>
	act(() => {
		vi.advanceTimersByTime(1000);
	});

/** A count the levels read did not give is not taken for an empty level, and no reason is made up for it. */
describe("RemoveLevelButton", () => {
	beforeEach(() => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
	});
	afterEach(() => {
		vi.useRealTimers();
	});

	it("is disabled without a reason while the level's unit count is not known", () => {
		render(
			<RemoveLevelButton
				level={initiatives}
				removal={{ isSaving: false, onRemove: vi.fn() }}
			/>,
		);
		const button = screen.getByRole("button", { name: "Remove" });

		fireEvent.mouseOver(button.parentElement as HTMLElement);

		expect(button).toBeDisabled();
		pastTheTooltipDelay();
		expect(screen.queryByRole("tooltip")).not.toBeInTheDocument();
	});

	it("has no reason to show for an empty level", () => {
		render(
			<RemoveLevelButton
				level={{ ...initiatives, unitCount: 0 }}
				removal={{ isSaving: false, onRemove: vi.fn() }}
			/>,
		);
		const button = screen.getByRole("button", { name: "Remove" });

		fireEvent.mouseOver(button.parentElement as HTMLElement);

		expect(button).toBeEnabled();
		pastTheTooltipDelay();
		expect(screen.queryByRole("tooltip")).not.toBeInTheDocument();
	});
});
