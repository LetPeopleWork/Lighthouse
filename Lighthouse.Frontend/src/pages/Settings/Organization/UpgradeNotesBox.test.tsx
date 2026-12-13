import { act, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes, useParams } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { UserAuthorizationSummary } from "../../../models/Authorization/RbacModels";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLicensingService,
	createMockRbacService,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import TerminologyTab from "./TerminologyTab";

/**
 * What a System Admin sees on Organization -> Structure & terms after the upgrade: a box "After the upgrade" above
 * the Levels box that names each unit reading no Work Item types, with a way to its settings, and each type a
 * connection reads on both levels, with Dismiss. Nobody else sees the box, and it never shows empty: not while the
 * notes or the permissions are on their way, and not when there is nothing to say.
 */

const JIRA = "letpeoplework.atlassian.net";

const ROADMAP_CREW = 7;

const JIRA_CONNECTION = 3;

const AFTER_THE_UPGRADE = "After the upgrade";

const COULD_NOT_LOAD_THE_NOTES = "Could not load the upgrade notes.";

const COULD_NOT_SAVE = "Could not save. Try again.";

const TWO_LEVELS = "Your organization has two levels.";

const roadmapCrewNeedsATypeLine = {
	level: 1,
	unitId: ROADMAP_CREW,
	unitName: "Roadmap Crew",
	connectionName: JIRA,
};

const epicOnBothLevelsLine = {
	connectionId: JIRA_CONNECTION,
	connectionName: JIRA,
	type: "Epic",
};

const bothLines = {
	needsItemTypes: [roadmapCrewNeedsATypeLine],
	typesOnBothLevels: [epicOnBothLevelsLine],
	movedItems: [],
};

const noLines = { needsItemTypes: [], typesOnBothLevels: [], movedItems: [] };

const checkoutMovedOutOfTwoDeliveries = {
	needsItemTypes: [],
	typesOnBothLevels: [],
	movedItems: [
		{
			referenceId: "CHK-1",
			itemName: "One-click checkout",
			lostByName: "Growth",
			holderName: "Payments",
			leftDeliveries: ["Spring release", "Summer release"],
		},
		{
			referenceId: "CHK-3",
			itemName: "Search",
			lostByName: "Growth",
			holderName: "Payments",
			leftDeliveries: [],
		},
	],
};

const onlyTheNeedsATypeLine = {
	needsItemTypes: [roadmapCrewNeedsATypeLine],
	typesOnBothLevels: [],
	movedItems: [],
};

const theSeededLevels = [
	{
		level: 1,
		ordinal: 1,
		unitSingular: "Team",
		unitPlural: "Teams",
		itemSingular: "Work Item",
		itemPlural: "Work Items",
	},
	{
		level: 2,
		ordinal: 2,
		unitSingular: "Portfolio",
		unitPlural: "Portfolios",
		itemSingular: "Feature",
		itemPlural: "Features",
	},
];

type Words = Record<string, string>;

const theDefaultWords: Words = {};

const anOrganisationsOwnWords: Words = {
	workItem: "Ticket",
	feature: "Initiative",
	teams: "Squads",
	portfolios: "Tribes",
};

const needsATypeSentence = (
	words: { workItem: string } = { workItem: "Work Item" },
) =>
	`Roadmap Crew (${JIRA}) reads no ${words.workItem} types and is not refreshed until one is ticked.`;

const epicOnBothLevelsSentence = (
	words: {
		workItem: string;
		feature: string;
		teams: string;
		portfolios: string;
	} = {
		workItem: "Work Item",
		feature: "Feature",
		teams: "Teams",
		portfolios: "Portfolios",
	},
) =>
	`On ${JIRA}, Epic is a ${words.workItem} type and a ${words.feature} type. ${words.teams} and ${words.portfolios} read it as before. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker.`;

const neverAnswers = <T,>() => new Promise<T>(() => {});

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
	adminTeamIds: [ROADMAP_CREW],
};

// ---------------------------------------------------------------------------------------------
// Steps
// ---------------------------------------------------------------------------------------------

type Visit = {
	getUpgradeNotes: ReturnType<typeof vi.fn>;
	dismissTypeOnBothLevels?: ReturnType<typeof vi.fn>;
	permissions?: () => Promise<UserAuthorizationSummary>;
	words?: Words;
};

const TheSettingsOfATeam = () => {
	const { id } = useParams();
	return <p>Settings of Team {id}</p>;
};

const openStructureAndTerms = ({
	getUpgradeNotes,
	dismissTypeOnBothLevels = vi.fn().mockResolvedValue(undefined),
	permissions = () => Promise.resolve(aSystemAdmin),
	words = theDefaultWords,
}: Visit) => {
	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi.fn().mockResolvedValue(
		Object.entries(words).map(([key, value], index) => ({
			id: index + 1,
			key,
			defaultValue: "",
			description: `The word for ${key}`,
			value,
		})),
	);
	const licensingService = createMockLicensingService();
	licensingService.getLicenseStatus = vi.fn().mockResolvedValue({
		hasLicense: true,
		isValid: true,
		canUsePremiumFeatures: true,
	});
	const rbacService = createMockRbacService();
	rbacService.getAuthorizationSummary =
		vi.fn<() => Promise<UserAuthorizationSummary>>(permissions);

	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				terminologyService,
				licensingService,
				rbacService,
				levelService: {
					getLevels: vi.fn().mockResolvedValue(theSeededLevels),
					getUpgradeNotes,
					dismissTypeOnBothLevels,
				},
			} as Parameters<typeof createMockApiServiceContext>[0])}
		>
			<TerminologyProvider>
				<MemoryRouter initialEntries={["/settings/organization/terminology"]}>
					<Routes>
						<Route
							path="/teams/:id/settings"
							element={<TheSettingsOfATeam />}
						/>
						<Route path="*" element={<TerminologyTab />} />
					</Routes>
				</MemoryRouter>
			</TerminologyProvider>
		</ApiServiceContext.Provider>,
	);

	return { dismissTypeOnBothLevels };
};

/** The innermost element whose whole text is this sentence, however the line splits it into parts. */
const theSentence = (sentence: string) =>
	screen.getByText(
		(_, element) =>
			element?.textContent === sentence &&
			Array.from(element.children).every(
				(child) => child.textContent !== sentence,
			),
	);

const queryTheSentence = (sentence: string) =>
	screen.queryByText(
		(_, element) =>
			element?.textContent === sentence &&
			Array.from(element.children).every(
				(child) => child.textContent !== sentence,
			),
	);

/** The smallest part of the page around the sentence that holds a control: the line itself. */
const theLineOf = (sentence: string) => {
	let line: HTMLElement | null = theSentence(sentence);
	while (
		line &&
		within(line).queryAllByRole("button").length === 0 &&
		within(line).queryAllByRole("link").length === 0
	) {
		line = line.parentElement;
	}
	if (!line) {
		throw new Error(`No control sits on the line "${sentence}".`);
	}
	return line;
};

const theWayToTheSettingsOn = (line: HTMLElement) =>
	within(line).queryByRole("button") ?? within(line).getByRole("link");

const theLevelsHaveLoaded = () => screen.findByText(TWO_LEVELS);

const everyAnswerHasArrived = async () => {
	await theLevelsHaveLoaded();
	await act(async () => {
		await new Promise((resolve) => setTimeout(resolve, 0));
	});
};

const thenThereIsNoBox = (why: string) => {
	expect(screen.queryByText(AFTER_THE_UPGRADE), why).toBeNull();
	expect(queryTheSentence(needsATypeSentence())).toBeNull();
	expect(queryTheSentence(epicOnBothLevelsSentence())).toBeNull();
};

afterEach(() => {
	vi.restoreAllMocks();
});

// ---------------------------------------------------------------------------------------------
// Scenarios
// ---------------------------------------------------------------------------------------------

describe("Structure & terms tab after the upgrade", () => {
	it("shows a System Admin a unit that reads no types with the way to its settings, and a type on both levels with Dismiss, above the Levels box", async () => {
		openStructureAndTerms({
			getUpgradeNotes: vi.fn().mockResolvedValue(bothLines),
		});

		const heading = await screen.findByText(AFTER_THE_UPGRADE);
		const needsAType = theLineOf(needsATypeSentence());
		const typeOnBothLevels = theLineOf(epicOnBothLevelsSentence());

		expect(
			within(needsAType).queryByRole("button", { name: "Dismiss" }),
			"A unit that reads no types cannot be dismissed: it leaves once a type is ticked",
		).toBeNull();
		expect(
			within(typeOnBothLevels).getByRole("button", { name: "Dismiss" }),
		).toBeVisible();
		expect(
			heading.compareDocumentPosition(screen.getByText(TWO_LEVELS)) &
				Node.DOCUMENT_POSITION_FOLLOWING,
			"After the upgrade sits above the Levels box",
		).toBeTruthy();

		await act(async () => userEvent.click(theWayToTheSettingsOn(needsAType)));

		expect(
			await screen.findByText(`Settings of Team ${ROADMAP_CREW}`),
			"The line of a Team leads to that Team's settings, where a type is ticked",
		).toBeVisible();
	});

	it("says both lines in the organisation's own words for Teams, Portfolios, Work Items and Features", async () => {
		openStructureAndTerms({
			getUpgradeNotes: vi.fn().mockResolvedValue(bothLines),
			words: anOrganisationsOwnWords,
		});

		await screen.findByText(AFTER_THE_UPGRADE);

		expect(
			theSentence(needsATypeSentence({ workItem: "Ticket" })),
		).toBeVisible();
		expect(
			theSentence(
				epicOnBothLevelsSentence({
					workItem: "Ticket",
					feature: "Initiative",
					teams: "Squads",
					portfolios: "Tribes",
				}),
			),
		).toBeVisible();
	});

	it("says which items the upgrade gave to the unit with the lower number, in the organisation's words, and which Deliveries they left", async () => {
		openStructureAndTerms({
			getUpgradeNotes: vi
				.fn()
				.mockResolvedValue(checkoutMovedOutOfTwoDeliveries),
			words: { portfolio: "Tribe", deliveries: "Releases" },
		});

		await screen.findByText(AFTER_THE_UPGRADE);

		expect(
			theSentence(
				"CHK-1 One-click checkout now belongs to Payments only. Growth read it too and no longer lists it (the Tribe with the lower number keeps it). Removed from Growth's Releases: Spring release, Summer release.",
			),
		).toBeVisible();
		expect(
			theSentence(
				"CHK-3 Search now belongs to Payments only. Growth read it too and no longer lists it (the Tribe with the lower number keeps it).",
			),
		).toBeVisible();
	});

	it("hides a type line once the System Admin dismisses it, and keeps the unit that still reads no types", async () => {
		const getUpgradeNotes = vi
			.fn()
			.mockResolvedValueOnce(bothLines)
			.mockResolvedValue(onlyTheNeedsATypeLine);
		const { dismissTypeOnBothLevels } = openStructureAndTerms({
			getUpgradeNotes,
		});
		const typeOnBothLevels = await waitFor(() =>
			theLineOf(epicOnBothLevelsSentence()),
		);

		await act(async () =>
			userEvent.click(
				within(typeOnBothLevels).getByRole("button", { name: "Dismiss" }),
			),
		);

		await waitFor(() =>
			expect(
				queryTheSentence(epicOnBothLevelsSentence()),
				"A dismissed type line leaves the box",
			).toBeNull(),
		);
		expect(dismissTypeOnBothLevels).toHaveBeenCalledWith(
			JIRA_CONNECTION,
			"Epic",
		);
		expect(theSentence(needsATypeSentence())).toBeVisible();
	});

	it("keeps a type line and says the dismissal could not be saved when it fails", async () => {
		const { dismissTypeOnBothLevels } = openStructureAndTerms({
			getUpgradeNotes: vi.fn().mockResolvedValue(bothLines),
			dismissTypeOnBothLevels: vi
				.fn()
				.mockRejectedValue(new Error("the call failed")),
		});
		const typeOnBothLevels = await waitFor(() =>
			theLineOf(epicOnBothLevelsSentence()),
		);

		await act(async () =>
			userEvent.click(
				within(typeOnBothLevels).getByRole("button", { name: "Dismiss" }),
			),
		);

		expect(await screen.findByText(COULD_NOT_SAVE)).toBeVisible();
		expect(dismissTypeOnBothLevels).toHaveBeenCalledTimes(1);
		expect(
			theSentence(epicOnBothLevelsSentence()),
			"A failed dismissal keeps the line it could not hide",
		).toBeVisible();
	});

	it("shows no box when the upgrade left nothing to say", async () => {
		openStructureAndTerms({
			getUpgradeNotes: vi.fn().mockResolvedValue(noLines),
		});

		await everyAnswerHasArrived();

		thenThereIsNoBox("With no lines there is no box, not an empty one");
	});

	it("shows no box while the upgrade notes are on their way", async () => {
		openStructureAndTerms({ getUpgradeNotes: vi.fn(() => neverAnswers()) });

		await everyAnswerHasArrived();

		thenThereIsNoBox("While the notes load there is no box, not an empty one");
		expect(screen.queryByText(COULD_NOT_LOAD_THE_NOTES)).toBeNull();
	});

	it("shows no box while the permissions are on their way, even when the notes have lines", async () => {
		openStructureAndTerms({
			getUpgradeNotes: vi.fn().mockResolvedValue(bothLines),
			permissions: () => neverAnswers<UserAuthorizationSummary>(),
		});

		await everyAnswerHasArrived();

		thenThereIsNoBox(
			"Before the permissions say who is asking, the box stays hidden rather than showing a non-admin the notes",
		);
	});

	it("says the upgrade notes could not be loaded, and Try again loads them", async () => {
		const getUpgradeNotes = vi
			.fn()
			.mockRejectedValueOnce(new Error("the call failed"))
			.mockResolvedValue(bothLines);
		openStructureAndTerms({ getUpgradeNotes });

		expect(await screen.findByText(COULD_NOT_LOAD_THE_NOTES)).toBeVisible();
		expect(queryTheSentence(epicOnBothLevelsSentence())).toBeNull();

		await act(async () =>
			userEvent.click(screen.getByRole("button", { name: "Try again" })),
		);

		await waitFor(() =>
			expect(theSentence(epicOnBothLevelsSentence())).toBeVisible(),
		);
		expect(theSentence(needsATypeSentence())).toBeVisible();
		expect(screen.queryByText(COULD_NOT_LOAD_THE_NOTES)).toBeNull();
	});

	it("never shows the box to a user who is no System Admin", async () => {
		openStructureAndTerms({
			getUpgradeNotes: vi.fn().mockResolvedValue(bothLines),
			permissions: () => Promise.resolve(aTeamAdminWhoIsNoSystemAdmin),
		});

		await everyAnswerHasArrived();

		thenThereIsNoBox(
			"Only System Admins act on what the upgrade found; nobody else sees the box",
		);
		expect(screen.queryByText(COULD_NOT_LOAD_THE_NOTES)).toBeNull();
	});
});
