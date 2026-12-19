import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import type { ILevelNames } from "../../../models/Levels/LevelNames";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ILevelService } from "../../../services/Api/LevelService";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockLicensingService,
	createMockRbacService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import LevelsBox from "./LevelsBox";

vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => vi.fn(),
}));

const aSystemAdmin = {
	isRbacEnabled: true,
	isSystemAdmin: true,
	canCreateTeam: true,
	canCreatePortfolio: true,
	adminTeamIds: [],
	adminPortfolioIds: [],
};

/** A level with nothing in it, so Remove is not held back by units; its number is the id it was given once. */
const anEmptyLevel = (
	level: number,
	ordinal: number,
	unit: [string, string],
	item: [string, string],
): ILevel => ({
	level: level as ILevel["level"],
	ordinal,
	unitSingular: unit[0],
	unitPlural: unit[1],
	itemSingular: item[0],
	itemPlural: item[1],
	unitCount: 0,
});

const teams = anEmptyLevel(
	1,
	1,
	["Team", "Teams"],
	["Work Item", "Work Items"],
);
const portfolios = anEmptyLevel(
	2,
	2,
	["Portfolio", "Portfolios"],
	["Feature", "Features"],
);
const programs = anEmptyLevel(
	3,
	3,
	["Program", "Programs"],
	["Change", "Changes"],
);

const solutions: ILevelNames = {
	unitSingular: "Solution",
	unitPlural: "Solutions",
	itemSingular: "Outcome",
	itemPlural: "Outcomes",
};

const THE_FOUR_FIELDS = [
	"Name (singular)",
	"Name (plural)",
	"Item name (singular)",
	"Item name (plural)",
] as const;

const aLevelServiceAnswering = (levels: readonly ILevel[]) => {
	const levelService = createMockLevelService();
	levelService.getLevels = vi.fn(() => Promise.resolve([...levels]));
	return levelService;
};

/** The Levels box as a System Admin sees it, on Premium or without it. */
const openTheLevelsBox = (levelService: ILevelService, isPremium: boolean) => {
	const rbacService = createMockRbacService();
	rbacService.getAuthorizationSummary = vi
		.fn()
		.mockResolvedValue(aSystemAdmin) as never;
	const licensingService = createMockLicensingService();
	licensingService.getLicenseStatus = vi
		.fn()
		.mockResolvedValue({ canUsePremiumFeatures: isPremium }) as never;
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				rbacService,
				licensingService,
				levelService,
			})}
		>
			<LevelsBox />
		</ApiServiceContext.Provider>,
	);
};

const theLevelsTable = async () =>
	screen.findByRole("table", { name: "Levels" });

const unitWordsOfTheRows = (table: HTMLElement) =>
	within(table)
		.getAllByRole("row")
		.slice(1)
		.map((row) => within(row).getAllByRole("cell")[1].textContent);

const rowOf = (table: HTMLElement, unitWords: string) => {
	const row = within(table)
		.getAllByRole("row")
		.find((candidate) => candidate.textContent?.includes(unitWords));
	if (!row) {
		throw new Error(`${unitWords} is not shown as a row of the Levels table.`);
	}
	return row;
};

const addButtonNamed = (name: string) => screen.findByRole("button", { name });

const namesTyped = async (names: ILevelNames) => {
	const dialog = await screen.findByRole("dialog");
	const field = (label: (typeof THE_FOUR_FIELDS)[number]) =>
		within(dialog).getByLabelText(label);
	await userEvent.type(field("Name (singular)"), names.unitSingular);
	await userEvent.type(field("Name (plural)"), names.unitPlural);
	await userEvent.type(field("Item name (singular)"), names.itemSingular);
	await userEvent.type(field("Item name (plural)"), names.itemPlural);
	return dialog;
};

/**
 * A level is added only on top. The Levels table lists the top level first and the Teams level last, with one
 * button above the table, named for the units of the top level, to add a level above it.
 */
describe("LevelsBox adding a level on top", () => {
	it.each([
		[
			"two levels",
			[teams, portfolios],
			["Portfolio · Portfolios", "Team · Teams"],
			"Portfolios",
		],
		[
			"three levels",
			[teams, portfolios, programs],
			["Program · Programs", "Portfolio · Portfolios", "Team · Teams"],
			"Programs",
		],
	])(
		"lists the top level first and the Teams last, with one Add button above the table and no plus on a row, given %s",
		async (_, levels, rowsTopToBottom, topUnits) => {
			openTheLevelsBox(aLevelServiceAnswering(levels), true);

			const table = await theLevelsTable();
			await within(table).findByText(rowsTopToBottom[0]);

			expect(unitWordsOfTheRows(table)).toEqual(rowsTopToBottom);
			expect(within(table).queryAllByRole("button", { name: /^\+/ })).toEqual(
				[],
			);
			const add = await addButtonNamed(`+ Add a level above ${topUnits}`);
			expect(screen.getAllByRole("button", { name: /^\+/ })).toEqual([add]);
			expect(
				table.compareDocumentPosition(add) & Node.DOCUMENT_POSITION_PRECEDING,
			).toBeTruthy();
		},
	);

	it("keeps Edit on every row and Remove on the top row only", async () => {
		openTheLevelsBox(
			aLevelServiceAnswering([teams, portfolios, programs]),
			true,
		);

		const table = await theLevelsTable();
		await within(table).findByText("Program · Programs");

		for (const unitWords of [
			"Program · Programs",
			"Portfolio · Portfolios",
			"Team · Teams",
		]) {
			expect(
				within(rowOf(table, unitWords)).getByRole("button", { name: "Edit" }),
			).toBeInTheDocument();
		}
		expect(within(table).getAllByRole("button", { name: "Remove" })).toEqual([
			within(rowOf(table, "Program · Programs")).getByRole("button", {
				name: "Remove",
			}),
		]);
	});

	it("saves the typed names as a new top level and reads the levels again", async () => {
		const levelService = aLevelServiceAnswering([teams, portfolios, programs]);
		levelService.addLevelOnTop = vi.fn().mockResolvedValue(undefined);
		openTheLevelsBox(levelService, true);

		await userEvent.click(await addButtonNamed("+ Add a level above Programs"));
		const dialog = await namesTyped(solutions);
		const askedBefore = vi.mocked(levelService.getLevels).mock.calls.length;
		await userEvent.click(within(dialog).getByRole("button", { name: "Add" }));

		await waitFor(() =>
			expect(levelService.addLevelOnTop).toHaveBeenCalledWith(solutions),
		);
		expect(levelService.addLevelOnTop).toHaveBeenCalledTimes(1);
		await waitFor(() =>
			expect(
				vi.mocked(levelService.getLevels).mock.calls.length,
			).toBeGreaterThan(askedBefore),
		);
		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
	});

	it.each([
		["two levels", [teams, portfolios], "Portfolios"],
		["three levels", [teams, portfolios, programs], "Programs"],
	])(
		"disables Add with the Premium tooltip when %s exist without Premium and saves nothing",
		async (_, levels, topUnits) => {
			const levelService = aLevelServiceAnswering(levels);
			levelService.addLevelOnTop = vi.fn().mockResolvedValue(undefined);
			openTheLevelsBox(levelService, false);

			const add = await addButtonNamed(`+ Add a level above ${topUnits}`);
			await waitFor(() => expect(add).toBeDisabled());
			await userEvent.hover(add.parentElement ?? add);

			expect(await screen.findByRole("tooltip")).toHaveTextContent(
				"This feature requires a premium license",
			);
			await userEvent.click(add);
			expect(screen.queryByRole("dialog")).toBeNull();
			expect(levelService.addLevelOnTop).not.toHaveBeenCalled();
		},
	);

	it("lets an organization with the Teams alone add its second level without Premium", async () => {
		openTheLevelsBox(aLevelServiceAnswering([teams]), false);

		const add = await addButtonNamed("+ Add a level above Teams");
		await userEvent.click(add);

		expect(add).toBeEnabled();
		expect(await screen.findByRole("dialog")).toBeInTheDocument();
	});
});
