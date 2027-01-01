import { act, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { UserAuthorizationSummary } from "../../../models/Authorization/RbacModels";
import type { IUpgradeNotes } from "../../../models/Levels/UpgradeNotes";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockOrganisationApi,
	createMockRbacService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import UpgradeNotesBox from "./UpgradeNotesBox";

/**
 * The box on its own: how a type line behaves while its dismissal is saved and once it is done, and where the line of
 * a Portfolio leads. The page-level scenarios live in UpgradeNotesBox.test.tsx.
 */

const CONFIGURATION_ISSUES = "Configuration issues";

const COULD_NOT_SAVE = "Could not save. Try again.";

const EPIC_ON_BOTH_LEVELS =
	"On Jira, Epic is a Work Item type and a Feature type. Teams and Portfolios read it as before. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker.";

const onlyTheEpicLine: IUpgradeNotes = {
	needsItemTypes: [],
	typesOnBothLevels: [
		{ connectionId: 3, connectionName: "Jira", type: "Epic" },
	],
	movedItems: [],
};

const onlyAPortfolioReadingNoTypes: IUpgradeNotes = {
	needsItemTypes: [
		{
			level: 2,
			unitId: 12,
			unitName: "Platform Tribe",
			connectionName: "Jira",
		},
	],
	typesOnBothLevels: [],
	movedItems: [],
};

const aSystemAdmin: UserAuthorizationSummary = {
	isRbacEnabled: true,
	isSystemAdmin: true,
	canCreateTeam: true,
	canCreatePortfolio: true,
	adminTeamIds: [],
	adminPortfolioIds: [],
};

const showTheBox = (
	getUpgradeNotes: ReturnType<typeof vi.fn>,
	dismissTypeOnBothLevels: ReturnType<typeof vi.fn>,
) => {
	const terminologyService = createMockOrganisationApi();
	terminologyService.getTerminology = vi.fn().mockResolvedValue([]);
	const rbacService = createMockRbacService();
	rbacService.getAuthorizationSummary = vi.fn().mockResolvedValue(aSystemAdmin);

	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				organisationApi: terminologyService,
				rbacService,
				levelService: {
					getLevels: vi.fn().mockResolvedValue([]),
					getUpgradeNotes,
					dismissTypeOnBothLevels,
				},
			} as Parameters<typeof createMockApiServiceContext>[0])}
		>
			<TerminologyProvider>
				<MemoryRouter>
					<UpgradeNotesBox />
				</MemoryRouter>
			</TerminologyProvider>
		</ApiServiceContext.Provider>,
	);
};

const dismissButton = () => screen.getByRole("button", { name: "Dismiss" });

afterEach(() => {
	vi.restoreAllMocks();
});

describe("UpgradeNotesBox", () => {
	it("shows a box with only a type line, says nothing of a failure before one, and holds Dismiss while the dismissal is saved", async () => {
		showTheBox(
			vi.fn().mockResolvedValue(onlyTheEpicLine),
			vi.fn(() => new Promise<void>(() => {})),
		);

		expect(await screen.findByText(CONFIGURATION_ISSUES)).toBeVisible();
		expect(screen.getByText(EPIC_ON_BOTH_LEVELS)).toBeVisible();
		expect(screen.queryByText(COULD_NOT_SAVE)).toBeNull();
		expect(dismissButton()).toBeEnabled();

		await act(async () => userEvent.click(dismissButton()));

		expect(dismissButton()).toBeDisabled();
		expect(screen.queryByText(COULD_NOT_SAVE)).toBeNull();
	});

	it("hides a dismissed type line at once and asks for the notes again, even while they still name it", async () => {
		const getUpgradeNotes = vi.fn().mockResolvedValue(onlyTheEpicLine);
		showTheBox(getUpgradeNotes, vi.fn().mockResolvedValue(undefined));
		await screen.findByText(EPIC_ON_BOTH_LEVELS);

		await act(async () => userEvent.click(dismissButton()));

		await waitFor(() => expect(getUpgradeNotes).toHaveBeenCalledTimes(2));
		expect(screen.queryByText(EPIC_ON_BOTH_LEVELS)).toBeNull();
	});

	it("leads the line of a Portfolio that reads no types to that Portfolio's settings", async () => {
		showTheBox(
			vi.fn().mockResolvedValue(onlyAPortfolioReadingNoTypes),
			vi.fn(),
		);

		expect(
			await screen.findByRole("link", { name: "Open settings" }),
		).toHaveAttribute("href", "/levels/2/units/12/settings");
	});
});
