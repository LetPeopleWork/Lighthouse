import { render, screen } from "@testing-library/react";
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
});
