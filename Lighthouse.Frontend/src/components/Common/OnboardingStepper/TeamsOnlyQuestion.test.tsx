import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import TeamsOnlyQuestion from "./TeamsOnlyQuestion";

const level = (ordinal: number, unitPlural: string): ILevel => ({
	level: unitPlural,
	ordinal,
	unitSingular: unitPlural,
	unitPlural,
	itemSingular: "Item",
	itemPlural: "Items",
	unitCount: 0,
});

describe("TeamsOnlyQuestion", () => {
	it("asks about the level above, whichever order the levels arrive in", () => {
		render(
			<TeamsOnlyQuestion
				levels={[level(2, "Portfolios"), level(1, "Teams")]}
				onKeepBothLevels={vi.fn()}
				onTeamsOnly={vi.fn()}
			/>,
		);

		expect(
			screen.getByText("Do you also group Teams into Portfolios?"),
		).toBeVisible();
		expect(
			screen.getByRole("button", { name: "Yes, Teams and Portfolios" }),
		).toBeVisible();
		expect(screen.getByRole("button", { name: /^Teams only/ })).toBeVisible();
	});

	it("asks about the level above when the levels arrive in order", () => {
		render(
			<TeamsOnlyQuestion
				levels={[level(1, "Teams"), level(2, "Portfolios")]}
				onKeepBothLevels={vi.fn()}
				onTeamsOnly={vi.fn()}
			/>,
		);

		expect(
			screen.getByText("Do you also group Teams into Portfolios?"),
		).toBeVisible();
	});

	it("shows no failure line before anything was chosen", () => {
		render(
			<TeamsOnlyQuestion
				levels={[level(1, "Teams"), level(2, "Portfolios")]}
				onKeepBothLevels={vi.fn()}
				onTeamsOnly={vi.fn()}
			/>,
		);

		expect(screen.queryByText("Could not save. Try again.")).toBeNull();
	});

	it("disables both choices while the removal is under way, so a second click removes nothing twice", async () => {
		const user = userEvent.setup({ pointerEventsCheck: 0 });
		let finish: () => void = () => undefined;
		const onTeamsOnly = vi.fn(
			() =>
				new Promise<void>((resolve) => {
					finish = resolve;
				}),
		);
		render(
			<TeamsOnlyQuestion
				levels={[level(1, "Teams"), level(2, "Portfolios")]}
				onKeepBothLevels={vi.fn()}
				onTeamsOnly={onTeamsOnly}
			/>,
		);

		await user.click(screen.getByRole("button", { name: /^Teams only/ }));
		await user.click(screen.getByRole("button", { name: /^Teams only/ }));

		expect(onTeamsOnly).toHaveBeenCalledTimes(1);
		expect(screen.getByRole("button", { name: /^Teams only/ })).toBeDisabled();
		expect(
			screen.getByRole("button", { name: "Yes, Teams and Portfolios" }),
		).toBeDisabled();

		finish();
		await waitFor(() =>
			expect(screen.getByRole("button", { name: /^Teams only/ })).toBeEnabled(),
		);
	});

	it("hides an earlier failure line while the next try is under way", async () => {
		const user = userEvent.setup();
		let finish: () => void = () => undefined;
		const onTeamsOnly = vi
			.fn<() => Promise<void>>()
			.mockRejectedValueOnce(new Error("offline"))
			.mockImplementationOnce(
				() =>
					new Promise<void>((resolve) => {
						finish = resolve;
					}),
			);
		render(
			<TeamsOnlyQuestion
				levels={[level(1, "Teams"), level(2, "Portfolios")]}
				onKeepBothLevels={vi.fn()}
				onTeamsOnly={onTeamsOnly}
			/>,
		);

		await user.click(screen.getByRole("button", { name: /^Teams only/ }));
		expect(await screen.findByText("Could not save. Try again.")).toBeVisible();

		await user.click(screen.getByRole("button", { name: /^Teams only/ }));

		expect(screen.queryByText("Could not save. Try again.")).toBeNull();
		finish();
		await waitFor(() =>
			expect(screen.getByRole("button", { name: /^Teams only/ })).toBeEnabled(),
		);
	});
});
