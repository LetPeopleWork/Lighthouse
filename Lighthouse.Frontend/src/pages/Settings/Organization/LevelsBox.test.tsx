import { act, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { tabByAddress } from "../../../models/Settings/settingsAreas";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLicensingService,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import TerminologyTab from "./TerminologyTab";

/**
 * What a person sees on Organization -> Structure & terms: a read-only Levels box above the Terminology list, with
 * the two levels in the words the levels hold, and its loading and failure looks. The levels are what GET levels
 * answers; the words of Terminology are left at their defaults here, so a box that reads Terminology instead of the
 * levels shows "Team · Teams" and fails.
 */

const theTwoLevels = [
	{
		level: "Team",
		ordinal: 1,
		unitSingular: "Squad",
		unitPlural: "Squads",
		itemSingular: "Task",
		itemPlural: "Tasks",
	},
	{
		level: "Portfolio",
		ordinal: 2,
		unitSingular: "Portfolio",
		unitPlural: "Portfolios",
		itemSingular: "Feature",
		itemPlural: "Features",
	},
];

const theDefaultTeamWords = [
	["team", "Team"],
	["teams", "Teams"],
	["workItem", "Work Item"],
	["workItems", "Work Items"],
].map(([key, defaultValue], index) => ({
	id: index + 1,
	key,
	defaultValue,
	description: `The word for ${defaultValue}`,
	value: "",
}));

const COULD_NOT_LOAD_THE_LEVELS = "Could not load the levels.";
const TWO_LEVELS = "Your organization has two levels.";

const neverAnswers = <T,>() => new Promise<T>(() => {});

// ---------------------------------------------------------------------------------------------
// Steps
// ---------------------------------------------------------------------------------------------

const openStructureAndTerms = (getLevels: ReturnType<typeof vi.fn>) => {
	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi
		.fn()
		.mockResolvedValue(theDefaultTeamWords);
	const licensingService = createMockLicensingService();
	licensingService.getLicenseStatus = vi.fn().mockResolvedValue({
		hasLicense: true,
		isValid: true,
		canUsePremiumFeatures: true,
	});

	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				terminologyService,
				licensingService,
				levelService: { getLevels },
			} as Parameters<typeof createMockApiServiceContext>[0])}
		>
			<TerminologyProvider>
				<TerminologyTab />
			</TerminologyProvider>
		</ApiServiceContext.Provider>,
	);
};

const theTerminologyListHasLoaded = async () =>
	waitFor(() =>
		expect(
			screen.queryByText("Loading terminology configuration..."),
		).toBeNull(),
	);

const theLevelRow = (unit: RegExp) => screen.getByRole("row", { name: unit });

const theLevelRows = () =>
	screen.queryAllByRole("row").filter((row) => row.textContent?.includes("·"));

const thenTheLevelReads = (
	unit: RegExp,
	number: string,
	unitWords: RegExp,
	itemWords: RegExp,
	role: string,
) => {
	const row = theLevelRow(unit);
	expect(
		within(row).getByText(number),
		`The row of level ${number} shows its number`,
	).toBeVisible();
	expect(row).toHaveTextContent(unitWords);
	expect(row).toHaveTextContent(itemWords);
	expect(row).toHaveTextContent(role);
};

const somethingIsDimmed = () =>
	Array.from(document.body.querySelectorAll("*")).some(
		(element) => getComputedStyle(element).opacity === "0.4",
	);

const thenNoLevelNameIsShown = () => {
	expect(
		screen.queryByText(/·/),
		"No unit or item names show before the levels are loaded",
	).toBeNull();
	expect(screen.queryByText(/Squad|Task/)).toBeNull();
	expect(theLevelRows()).toHaveLength(0);
};

afterEach(() => {
	vi.restoreAllMocks();
});

// ---------------------------------------------------------------------------------------------
// Scenarios
// ---------------------------------------------------------------------------------------------

describe("Structure & terms tab", () => {
	it("is the Organization tab that was called Terminology, at the same address", () => {
		const found = tabByAddress("organization", "terminology");

		expect(
			found?.tab.label,
			"The Organization tab holding the levels and the terms reads Structure & terms",
		).toBe("Structure & terms");
		expect(found?.tab.testId).toBe("terminology-tab");
		expect(tabByAddress("organization", "configuration")?.tab.slug).toBe(
			"terminology",
		);
	});

	it("shows the two levels in the words the levels hold, read-only, above the Terminology list", async () => {
		const getLevels = vi.fn().mockResolvedValue(theTwoLevels);

		openStructureAndTerms(getLevels);

		const sentence = await screen.findByText(TWO_LEVELS);
		thenTheLevelReads(
			/Squad · Squads/,
			"1",
			/Squad · Squads/,
			/Task · Tasks/,
			"Where the work is done",
		);
		thenTheLevelReads(
			/Portfolio · Portfolios/,
			"2",
			/Portfolio · Portfolios/,
			/Feature · Features/,
			"Groups the level below",
		);
		expect(theLevelRows(), "One row per level, two levels in all").toHaveLength(
			2,
		);
		expect(
			screen.queryByText(/Team · Teams/),
			"The box shows the words the levels hold, never Terminology's defaults",
		).toBeNull();
		expect(
			screen.queryByRole("button", { name: /edit/i }),
			"The box is read-only",
		).toBeNull();
		expect(
			screen.queryByText(/types/i),
			"The box has no types column",
		).toBeNull();
		expect(
			sentence.compareDocumentPosition(
				screen.getByText("Terminology Configuration"),
			) & Node.DOCUMENT_POSITION_FOLLOWING,
			"The Levels box sits above the Terminology list",
		).toBeTruthy();
	});

	it("dims the Levels box under a spinner and shows no names while the levels are on their way", async () => {
		openStructureAndTerms(vi.fn(() => neverAnswers()));

		await theTerminologyListHasLoaded();

		expect(
			screen.getByRole("progressbar"),
			"The Levels box says it is loading rather than showing nothing",
		).toBeInTheDocument();
		expect(somethingIsDimmed(), "The box is dimmed while it loads").toBe(true);
		thenNoLevelNameIsShown();
		expect(screen.queryByText(COULD_NOT_LOAD_THE_LEVELS)).toBeNull();
	});

	it("says the levels could not be loaded, never no levels, and Try again loads them", async () => {
		const getLevels = vi
			.fn()
			.mockRejectedValueOnce(new Error("the call failed"))
			.mockResolvedValueOnce(theTwoLevels);
		openStructureAndTerms(getLevels);

		expect(await screen.findByText(COULD_NOT_LOAD_THE_LEVELS)).toBeVisible();
		thenNoLevelNameIsShown();
		expect(screen.queryByText(TWO_LEVELS)).toBeNull();

		await act(async () =>
			userEvent.click(screen.getByRole("button", { name: "Try again" })),
		);

		expect(await screen.findByText(TWO_LEVELS)).toBeVisible();
		expect(theLevelRow(/Squad · Squads/)).toHaveTextContent(/Task · Tasks/);
		expect(screen.queryByText(COULD_NOT_LOAD_THE_LEVELS)).toBeNull();
		expect(getLevels).toHaveBeenCalledTimes(2);
	});
});
