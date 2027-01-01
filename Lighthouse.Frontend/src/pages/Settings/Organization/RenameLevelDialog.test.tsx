import { act, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, type Mock, vi } from "vitest";
import type { UserAuthorizationSummary } from "../../../models/Authorization/RbacModels";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	TerminologyProvider,
	useTerminology,
} from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLicensingService,
	createMockOrganisationApi,
	createMockRbacService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import TerminologyTab from "./TerminologyTab";

/**
 * A System Admin with Premium renames a level from the Levels box on Organization -> Structure & terms: Edit on the
 * level's row opens "Rename level N" with its unit and item, singular and plural. A saved rename closes the dialog,
 * is counted once, and every screen then reads the new words. An empty field cannot be saved, and a failed save keeps
 * what was typed. Without Premium the Edit button is disabled and says why; someone who is no System Admin sees none.
 * The Terminology list no longer offers the eight words that name the levels.
 */

const { reportUsage } = vi.hoisted(() => ({ reportUsage: vi.fn() }));
vi.mock(
	"../../../services/UsageData/usageDataReporter",
	async (importOriginal) => ({
		...(await importOriginal<
			typeof import("../../../services/UsageData/usageDataReporter")
		>()),
		useUsageDataReporter: () => reportUsage,
	}),
);

const NEEDS_A_NAME = "Needs a name";

const COULD_NOT_SAVE = "Could not save. Try again.";

const TWO_LEVELS = /Your organization has two levels/;

const levelOne = (names: string[]) => ({
	level: 1 as const,
	ordinal: 1,
	unitSingular: names[0],
	unitPlural: names[1],
	itemSingular: names[2],
	itemPlural: names[3],
});

const levelTwo = {
	level: 2 as const,
	ordinal: 2,
	unitSingular: "Portfolio",
	unitPlural: "Portfolios",
	itemSingular: "Feature",
	itemPlural: "Features",
};

const SEEDED = ["Team", "Teams", "Work Item", "Work Items"];

const SQUAD = ["Squad", "Squads", "Task", "Tasks"];

const theStructureWords: [string, string][] = [
	["team", "Team"],
	["teams", "Teams"],
	["workItem", "Work Item"],
	["workItems", "Work Items"],
	["portfolio", "Portfolio"],
	["portfolios", "Portfolios"],
	["feature", "Feature"],
	["features", "Features"],
];

const terminologyAnswering = (levelOneWords: string[]) => [
	...theStructureWords.map(([key, defaultValue], index) => ({
		id: index + 1,
		key,
		defaultValue,
		description: `The word for ${defaultValue}`,
		value: index < 4 ? levelOneWords[index] : "",
		namesALevel: true,
	})),
	{
		id: 9,
		key: "cycleTime",
		defaultValue: "Cycle Time",
		description: "The word for Cycle Time",
		value: "",
		namesALevel: false,
	},
];

const aSystemAdmin: UserAuthorizationSummary = {
	isRbacEnabled: true,
	isSystemAdmin: true,
	canCreateTeam: true,
	canCreatePortfolio: true,
	adminTeamIds: [],
	adminPortfolioIds: [],
};

const aTeamAdminWhoIsNoSystemAdmin: UserAuthorizationSummary = {
	...aSystemAdmin,
	isSystemAdmin: false,
	adminTeamIds: [7],
};

// ---------------------------------------------------------------------------------------------
// Steps
// ---------------------------------------------------------------------------------------------

/** Any other screen of the product, reading the word for a Team as every screen does. */
const AnotherScreen = () => {
	const { getTerm } = useTerminology();
	return <p>{`Another screen says ${getTerm("team")}`}</p>;
};

type SaveTheNames = Mock<(level: 1 | 2, names: unknown) => Promise<void>>;

type Visit = {
	permissions?: UserAuthorizationSummary;
	premium?: boolean;
	renameLevel?: SaveTheNames;
};

const openStructureAndTerms = ({
	permissions = aSystemAdmin,
	premium = true,
	renameLevel = vi
		.fn<(level: 1 | 2, names: unknown) => Promise<void>>()
		.mockResolvedValue(undefined),
}: Visit = {}) => {
	let levelOneWords = SEEDED;
	const theRenameIsSaved = vi.fn(async (level: 1 | 2, names: unknown) => {
		await renameLevel(level, names);
		levelOneWords = SQUAD;
	});

	const terminologyService = createMockOrganisationApi();
	terminologyService.getTerminology = vi.fn(async () =>
		terminologyAnswering(levelOneWords),
	);
	const licensingService = createMockLicensingService();
	licensingService.getLicenseStatus = vi.fn().mockResolvedValue({
		hasLicense: premium,
		isValid: premium,
		canUsePremiumFeatures: premium,
	});
	const rbacService = createMockRbacService();
	rbacService.getAuthorizationSummary = vi.fn().mockResolvedValue(permissions);

	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				organisationApi: terminologyService,
				licensingService,
				rbacService,
				levelService: {
					getLevels: vi.fn(async () => [levelOne(levelOneWords), levelTwo]),
					getUpgradeNotes: vi.fn().mockResolvedValue({
						needsItemTypes: [],
						typesOnBothLevels: [],
						movedItems: [],
					}),
					renameLevel: theRenameIsSaved,
				},
			} as Parameters<typeof createMockApiServiceContext>[0])}
		>
			<TerminologyProvider>
				<MemoryRouter initialEntries={["/settings/organization/terminology"]}>
					<AnotherScreen />
					<TerminologyTab />
				</MemoryRouter>
			</TerminologyProvider>
		</ApiServiceContext.Provider>,
	);

	return { renameLevel, permissionsAsked: rbacService.getAuthorizationSummary };
};

const everyAnswerHasArrived = async (
	permissionsAsked: ReturnType<typeof vi.fn> | (() => unknown),
) => {
	await theLevelsHaveLoaded();
	await screen.findByRole("textbox", { name: "Cycle Time" });
	await waitFor(() => expect(permissionsAsked).toHaveBeenCalled());
	await act(async () => {
		await new Promise((resolve) => setTimeout(resolve, 0));
	});
};

const theLevelsHaveLoaded = () => screen.findByText(TWO_LEVELS);

const theRowOfLevelOne = async () => {
	const unit = await screen.findByText("Team · Teams");
	const row = unit.closest("tr");
	if (!row) {
		throw new Error("Level 1 is not shown as a row of the Levels box.");
	}
	return row;
};

const theEditButtonOfLevelOne = async () =>
	within(await theRowOfLevelOne()).findByRole("button", { name: /edit/i });

const openRenameLevelOne = async () => {
	await userEvent.click(await theEditButtonOfLevelOne());
	return screen.findByRole("dialog", { name: "Rename level 1" });
};

const retype = async (dialog: HTMLElement, from: string, to: string) => {
	const field = within(dialog).getByDisplayValue(from);
	await userEvent.clear(field);
	await userEvent.type(field, to);
};

const typeTheNames = async (dialog: HTMLElement, names: string[]) => {
	await retype(dialog, SEEDED[0], names[0]);
	await retype(dialog, SEEDED[1], names[1]);
	await retype(dialog, SEEDED[2], names[2]);
	await retype(dialog, SEEDED[3], names[3]);
};

const theSaveButtonIn = (dialog: HTMLElement) =>
	within(dialog).getByRole("button", { name: "Save" });

afterEach(() => {
	reportUsage.mockClear();
	vi.restoreAllMocks();
});

// ---------------------------------------------------------------------------------------------
// Scenarios
// ---------------------------------------------------------------------------------------------

describe("Renaming a level on Structure & terms", () => {
	it("opens with the level's names and refuses to save while a name is empty or blank", async () => {
		const { renameLevel } = openStructureAndTerms();

		const dialog = await openRenameLevelOne();
		for (const seeded of SEEDED) {
			expect(
				within(dialog).getByDisplayValue(seeded),
				`The dialog must open with the name ${seeded} the row shows, so the admin changes only what they mean to.`,
			).toBeInTheDocument();
		}
		await userEvent.clear(within(dialog).getByDisplayValue("Work Items"));
		const teams = within(dialog).getByDisplayValue("Teams");
		await userEvent.clear(teams);
		await userEvent.type(teams, "   ");

		expect(
			within(dialog).getAllByText(NEEDS_A_NAME),
			"Each empty or blank field must say it needs a name, so the admin sees what to fill in.",
		).toHaveLength(2);
		expect(
			theSaveButtonIn(dialog),
			"A level needs all four names, so Save stays disabled while one is empty or blank.",
		).toBeDisabled();
		expect(renameLevel).not.toHaveBeenCalled();
	});

	it("saves the new names once, closes, counts the rename and every screen reads the new words", async () => {
		const { renameLevel } = openStructureAndTerms();
		const dialog = await openRenameLevelOne();
		await typeTheNames(dialog, SQUAD);

		await userEvent.click(theSaveButtonIn(dialog));

		await waitFor(() =>
			expect(
				screen.queryByRole("dialog", { name: "Rename level 1" }),
				"A saved rename closes the dialog.",
			).toBeNull(),
		);
		expect(renameLevel).toHaveBeenCalledTimes(1);
		expect(renameLevel).toHaveBeenCalledWith(1, {
			unitSingular: "Squad",
			unitPlural: "Squads",
			itemSingular: "Task",
			itemPlural: "Tasks",
		});
		expect(
			await screen.findByText("Another screen says Squad"),
			"Every screen reads the word for a Team from Terminology, so after the rename it must read Squad, not the old word.",
		).toBeInTheDocument();
		expect(
			await screen.findByText("Squad · Squads"),
			"The Levels box must show the new names once the rename is saved.",
		).toBeInTheDocument();
		expect(reportUsage.mock.calls).toEqual([[{ name: "LevelRenamed" }]]);
	});

	it("keeps the dialog and what was typed when the save fails, and disables Save while it saves", async () => {
		let failTheSave: (reason: Error) => void = () => {};
		const renameLevel: SaveTheNames = vi.fn(
			(_level: 1 | 2, _names: unknown) =>
				new Promise<void>((_, reject) => {
					failTheSave = reject;
				}),
		);
		openStructureAndTerms({ renameLevel });
		const dialog = await openRenameLevelOne();
		await typeTheNames(dialog, SQUAD);

		await userEvent.click(theSaveButtonIn(dialog));

		expect(
			theSaveButtonIn(dialog),
			"While the rename is saving, Save is disabled so it is not sent twice.",
		).toBeDisabled();
		failTheSave(new Error("The server could not save the names."));
		expect(
			await within(dialog).findByText(COULD_NOT_SAVE),
			"A failed save must say so and keep the dialog open.",
		).toBeInTheDocument();
		expect(within(dialog).getByDisplayValue("Squads")).toBeInTheDocument();
		expect(theSaveButtonIn(dialog)).toBeEnabled();
		expect(reportUsage).not.toHaveBeenCalled();
	});

	it("disables Edit without Premium and explains it with the Premium explanation", async () => {
		openStructureAndTerms({ premium: false });

		const edit = await theEditButtonOfLevelOne();
		await waitFor(() =>
			expect(
				edit,
				"Renaming a level is Premium, so Edit is disabled on the free tier.",
			).toBeDisabled(),
		);
		await userEvent.hover(edit.parentElement ?? edit);

		expect(await screen.findByRole("tooltip")).toHaveTextContent(
			"This feature requires a premium license.",
		);
	});

	it("shows no Edit to someone who is no System Admin", async () => {
		const { permissionsAsked } = openStructureAndTerms({
			permissions: aTeamAdminWhoIsNoSystemAdmin,
		});

		await everyAnswerHasArrived(permissionsAsked);
		const row = await theRowOfLevelOne();

		expect(
			within(row).queryByRole("button", { name: /edit/i }),
			"Only a System Admin names the levels, so nobody else is offered Edit.",
		).toBeNull();
	});

	it("leaves the words that name a level out of the Terminology list", async () => {
		openStructureAndTerms();

		expect(
			await screen.findByRole("textbox", { name: "Cycle Time" }),
		).toBeInTheDocument();
		for (const [, word] of theStructureWords) {
			expect(
				screen.queryByRole("textbox", { name: word }),
				`The Terminology list must not offer ${word}: the levels own it now and are renamed in the Levels box.`,
			).toBeNull();
		}
	});
});
