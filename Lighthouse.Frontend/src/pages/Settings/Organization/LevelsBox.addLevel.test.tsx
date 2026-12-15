import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import type { ILevelNames } from "../../../models/Levels/LevelNames";
import { ApiError } from "../../../services/Api/ApiError";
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

const { reportUsage } = vi.hoisted(() => ({ reportUsage: vi.fn() }));
vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => reportUsage,
}));

const aSystemAdmin = {
	isRbacEnabled: true,
	isSystemAdmin: true,
	canCreateTeam: true,
	canCreatePortfolio: true,
	adminTeamIds: [],
	adminPortfolioIds: [],
};

const aViewer = { ...aSystemAdmin, isSystemAdmin: false };

/** A level as the levels read answers it; its number is the id it was given once, its ordinal its place from the Teams. */
const aLevel = (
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

const teams = aLevel(1, 1, ["Team", "Teams"], ["Work Item", "Work Items"]);
const portfolios = aLevel(
	2,
	2,
	["Portfolio", "Portfolios"],
	["Feature", "Features"],
);
const programs = aLevel(3, 3, ["Program", "Programs"], ["Change", "Changes"]);
const valueStreams = aLevel(
	4,
	4,
	["Value Stream", "Value Streams"],
	["Capability", "Capabilities"],
);

const twoLevels = [teams, portfolios];

const solutions: ILevelNames = {
	unitSingular: "Solution",
	unitPlural: "Solutions",
	itemSingular: "Outcome",
	itemPlural: "Outcomes",
};

const THE_FOUR_FIELDS = [
	"Unit (singular)",
	"Unit (plural)",
	"Item (singular)",
	"Item (plural)",
] as const;

const NEEDS_PREMIUM =
	"More than two levels need a Premium license. Add a Premium license under Settings, then add the level again.";

const aLevelServiceAnswering = (levels: readonly ILevel[]) => {
	const levelService = createMockLevelService();
	levelService.getLevels = vi.fn(() => Promise.resolve([...levels]));
	levelService.addLevelOnTop = vi.fn().mockResolvedValue(undefined);
	return levelService;
};

/** The Levels box as a Premium System Admin (or a viewer) sees it. */
const openTheLevelsBox = (
	levelService: ILevelService,
	permissions: object = aSystemAdmin,
) => {
	const rbacService = createMockRbacService();
	rbacService.getAuthorizationSummary = vi
		.fn()
		.mockResolvedValue(permissions) as never;
	const licensingService = createMockLicensingService();
	licensingService.getLicenseStatus = vi
		.fn()
		.mockResolvedValue({ canUsePremiumFeatures: true }) as never;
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

const addAboveTheTop = (topUnits: string) =>
	screen.findByRole("button", { name: `+ Add a level above ${topUnits}` });

const namesTyped = async (names: ILevelNames) => {
	const dialog = await screen.findByRole("dialog");
	const field = (label: (typeof THE_FOUR_FIELDS)[number]) =>
		within(dialog).getByLabelText(label);
	await userEvent.type(field("Unit (singular)"), names.unitSingular);
	await userEvent.type(field("Unit (plural)"), names.unitPlural);
	await userEvent.type(field("Item (singular)"), names.itemSingular);
	await userEvent.type(field("Item (plural)"), names.itemPlural);
	return dialog;
};

const addIn = (dialog: HTMLElement) =>
	within(dialog).getByRole("button", { name: "Add" });

beforeEach(() => {
	reportUsage.mockClear();
});

/**
 * A Premium System Admin adds a level on top with the one Add button above the Levels box. It opens the rename
 * fields, empty and without placeholders; Add reports LevelAdded with the new level's place counted from the Teams and
 * nothing else. A refused add shows the refusal's text and reads the levels again.
 */
describe("LevelsBox adding a level on top", () => {
	it.each([
		["the Teams alone", [teams], "Teams", "Second"],
		["two levels", twoLevels, "Portfolios", "Third"],
		[
			"four levels",
			[teams, portfolios, programs, valueStreams],
			"Value Streams",
			"FifthOrHigher",
		],
	])(
		"reports the new level on its place from the Teams after an add on top of %s",
		async (_, levels, topUnits, place) => {
			openTheLevelsBox(aLevelServiceAnswering(levels));

			await userEvent.click(await addAboveTheTop(topUnits));
			const dialog = await namesTyped(solutions);
			await userEvent.click(addIn(dialog));

			await waitFor(() =>
				expect(reportUsage).toHaveBeenCalledWith({
					name: "LevelAdded",
					levelPlace: place,
				}),
			);
			expect(reportUsage).toHaveBeenCalledTimes(1);
		},
	);

	it("opens the four names empty with no placeholder and keeps Add disabled until all four are typed", async () => {
		const levelService = aLevelServiceAnswering(twoLevels);
		openTheLevelsBox(levelService);

		await userEvent.click(await addAboveTheTop("Portfolios"));
		const dialog = await screen.findByRole("dialog");

		for (const label of THE_FOUR_FIELDS) {
			const field = within(dialog).getByLabelText(label);
			expect(field).toHaveValue("");
			expect(field).not.toHaveAttribute("placeholder");
		}
		expect(addIn(dialog)).toBeDisabled();
		expect(levelService.addLevelOnTop).not.toHaveBeenCalled();
	});

	it("shows the refusal's text, reads the levels again and reports nothing when the add is refused", async () => {
		const levelService = aLevelServiceAnswering(twoLevels);
		levelService.addLevelOnTop = vi
			.fn()
			.mockRejectedValue(
				new ApiError(
					403,
					NEEDS_PREMIUM,
					undefined,
					undefined,
					"level-needs-premium",
				),
			);
		openTheLevelsBox(levelService);

		await userEvent.click(await addAboveTheTop("Portfolios"));
		const dialog = await namesTyped(solutions);
		const askedBefore = vi.mocked(levelService.getLevels).mock.calls.length;
		await userEvent.click(addIn(dialog));

		expect(await within(dialog).findByText(NEEDS_PREMIUM)).toBeInTheDocument();
		await waitFor(() =>
			expect(
				vi.mocked(levelService.getLevels).mock.calls.length,
			).toBeGreaterThan(askedBefore),
		);
		expect(reportUsage).not.toHaveBeenCalled();
	});

	it("keeps Add busy while the add is on its way", async () => {
		const levelService = aLevelServiceAnswering(twoLevels);
		levelService.addLevelOnTop = vi.fn(() => new Promise<never>(() => {}));
		openTheLevelsBox(levelService);

		await userEvent.click(await addAboveTheTop("Portfolios"));
		const dialog = await namesTyped(solutions);
		await userEvent.click(addIn(dialog));

		await waitFor(() => expect(addIn(dialog)).toBeDisabled());
		expect(levelService.addLevelOnTop).toHaveBeenCalledTimes(1);
	});

	it("offers a viewer no way to add a level", async () => {
		openTheLevelsBox(aLevelServiceAnswering(twoLevels), aViewer);

		await screen.findByText("Portfolio · Portfolios");

		expect(screen.queryByRole("button", { name: /^\+/ })).toBeNull();
	});
});
