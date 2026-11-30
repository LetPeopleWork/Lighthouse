import { act, fireEvent, render, screen } from "@testing-library/react";
import { vi } from "vitest";
import LevelFreshnessRow from "./LevelFreshnessRow";

const whenTheRowIsShown = (onSave: () => Promise<boolean>) => {
	render(
		<LevelFreshnessRow
			levelId="Team"
			levelName="Squads"
			savedMinutes={240}
			onSave={onSave}
		/>,
	);
	return screen.getByRole("spinbutton", {
		name: "Squads freshness in minutes",
	});
};

const typeAndLeave = async (field: HTMLElement, value: string) => {
	fireEvent.change(field, { target: { value } });
	fireEvent.blur(field);
	// Lets the save that leaving the field started settle before the test reads the row.
	await act(() => Promise.resolve());
};

describe("One level's freshness row", () => {
	it("is named after its level, accepts 1 minute as the smallest value and saves it", async () => {
		const onSave = vi.fn().mockResolvedValue(true);
		const field = whenTheRowIsShown(onSave);

		expect(field).toHaveAttribute("min", "1");
		await typeAndLeave(field, "1");

		expect(screen.queryByText("At least 1 minute")).not.toBeInTheDocument();
		expect(onSave).toHaveBeenCalledWith("Team", 1);
	});

	it("keeps the value the admin typed once it is saved", async () => {
		const field = whenTheRowIsShown(vi.fn().mockResolvedValue(true));

		await typeAndLeave(field, "90");

		expect(field).toHaveValue(90);
	});
});
