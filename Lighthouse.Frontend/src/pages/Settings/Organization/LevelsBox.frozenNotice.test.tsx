import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockLicensingService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import LevelsBox from "./LevelsBox";
import RenameLevelDialog from "./RenameLevelDialog";

/**
 * What a person sees on Settings -> Structure & terms: without Premium, a notice says why the units above the level
 * right above the Teams are frozen, in the words of the levels; and the table and the rename dialog say "Name" and
 * "Item name", with a sentence that explains the levels.
 */

const level = (
	number: number,
	unitSingular: string,
	unitPlural: string,
	itemSingular: string,
	itemPlural: string,
) => ({
	level: number,
	ordinal: number,
	unitSingular,
	unitPlural,
	itemSingular,
	itemPlural,
});

const teams = level(1, "Team", "Teams", "Work Item", "Work Items");
const portfolios = level(2, "Portfolio", "Portfolios", "Epic", "Epics");
const strategies = level(
	3,
	"Strategy",
	"Strategies",
	"Initiative",
	"Initiatives",
);
const visions = level(4, "Vision", "Visions", "Theme", "Themes");

const NAME_TIP =
	"What you call one of these in your organization, for example a Portfolio or a Strategy. Lighthouse shows this word on every page of the level.";
const ITEM_NAME_TIP =
	'What you call the main thing these hold, in your own words. It is only a name and may differ from the types in your work tracking system: if you say "Feature" but track it as an Epic, enter Feature.';

const noticeFor = (frozen: string) =>
	`Without Premium, ${frozen} are frozen: you can open and delete them, but they are not refreshed and cannot be changed. Renew Premium to use them again.`;

const openTheLevelsBox = (
	levels: ReturnType<typeof level>[],
	canUsePremiumFeatures: boolean,
) => {
	const licensingService = createMockLicensingService();
	licensingService.getLicenseStatus = vi.fn().mockResolvedValue({
		hasLicense: canUsePremiumFeatures,
		isValid: canUsePremiumFeatures,
		canUsePremiumFeatures,
	});
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				licensingService,
				levelService: { getLevels: vi.fn().mockResolvedValue(levels) },
			} as Parameters<typeof createMockApiServiceContext>[0])}
		>
			<LevelsBox />
		</ApiServiceContext.Provider>,
	);
};

const FROZEN_NOTICE = /Without Premium, .* are frozen/;

describe("Levels box without Premium", () => {
	it("says why the units on the one level above the level right above the Teams are frozen", async () => {
		openTheLevelsBox([teams, portfolios, strategies], false);

		expect(await screen.findByText(noticeFor("Strategies"))).toBeVisible();
	});

	it("names every frozen level in the words of the levels, the top level last", async () => {
		openTheLevelsBox([teams, portfolios, strategies, visions], false);

		expect(
			await screen.findByText(noticeFor("Strategies and Visions")),
		).toBeVisible();
	});

	it("names three frozen levels with commas and a closing and, and counts five levels in digits", async () => {
		const missions = level(5, "Mission", "Missions", "Goal", "Goals");
		openTheLevelsBox([teams, portfolios, strategies, visions, missions], false);

		expect(
			await screen.findByText(noticeFor("Strategies, Visions, and Missions")),
		).toBeVisible();
		expect(
			screen.getByText(
				"Your organization has 5 levels: Missions hold Goals, Visions hold Themes, Strategies hold Initiatives, Portfolios hold Epics, and Teams hold Work Items.",
			),
		).toBeVisible();
	});

	it("joins the two levels of a small organization with a comma and and", async () => {
		openTheLevelsBox([teams, portfolios], true);

		expect(
			await screen.findByText(
				"Your organization has two levels: Portfolios hold Epics, and Teams hold Work Items.",
			),
		).toBeVisible();
	});

	it("shows no notice while the level right above the Teams is the top level", async () => {
		openTheLevelsBox([teams, portfolios], false);
		await screen.findByText(/Your organization has two levels/);
		expect(screen.queryByText(FROZEN_NOTICE)).toBeNull();
	});

	it("shows no notice with Premium, though a level above the one right above the Teams exists", async () => {
		openTheLevelsBox([teams, portfolios, strategies], true);
		await screen.findByText(/Your organization has three levels/);
		expect(screen.queryByText(FROZEN_NOTICE)).toBeNull();
	});
});

describe("Levels box words", () => {
	it("explains the levels in a sentence built from their words, and calls the columns Name and Item name with a tip each", async () => {
		openTheLevelsBox([teams, portfolios, strategies], true);

		expect(
			await screen.findByText(
				"Your organization has three levels: Strategies hold Initiatives, Portfolios hold Epics, and Teams hold Work Items.",
			),
		).toBeVisible();
		expect(screen.getByRole("columnheader", { name: /Name/ })).toBeVisible();
		expect(
			screen.getByRole("columnheader", { name: /Item name/ }),
		).toBeVisible();
		expect(screen.queryByRole("columnheader", { name: "Unit" })).toBeNull();
		expect(screen.queryByRole("columnheader", { name: "Item" })).toBeNull();

		await userEvent.click(screen.getByRole("button", { name: "About Name" }));
		expect(await screen.findByText(NAME_TIP)).toBeVisible();
		await userEvent.click(
			screen.getByRole("button", { name: "About Item name" }),
		);
		expect(await screen.findByText(ITEM_NAME_TIP)).toBeVisible();
	});
});

describe("RenameLevelDialog words", () => {
	it("calls its four fields Name and Item name and shows the same two texts as helper text", () => {
		render(
			<RenameLevelDialog level={teams} onSave={vi.fn()} onClose={vi.fn()} />,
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
		expect(screen.getByText(NAME_TIP)).toBeVisible();
		expect(screen.getByText(ITEM_NAME_TIP)).toBeVisible();
	});
});
