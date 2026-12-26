import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	type RenderResult,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type React from "react";
import { MemoryRouter, Route, Routes, useLocation } from "react-router";
import { expect, vi } from "vitest";
import {
	UsageDataConsentProvider,
	useUsageDataConsentIfKnown,
} from "../hooks/useUsageDataConsent";
import type { ILicenseStatus } from "../models/ILicenseStatus";
import type { ILevel } from "../models/Levels/Level";
import { TEAM_LEVEL } from "../models/Mapping/UnitLevel";
import { Portfolio, PortfolioSchema } from "../models/Portfolio/Portfolio";
import { Team, TeamSchema } from "../models/Team/Team";
import { TERMINOLOGY_KEYS } from "../models/TerminologyKeys";
import ReportsPage from "../modules/reports/all/ReportsPage";
import type {
	IReportAcrossOwners,
	IReportCreationOptions,
	IReportCreationOutcome,
	IReportCreationOwner,
	IReportRemovalOutcome,
	IReportsAcrossOwners,
} from "../modules/reports/models/ReportsAcrossOwners";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import type { IUsageDataService } from "../services/Api/UsageDataService";
import { TerminologyProvider } from "../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLicensingService,
	createMockPortfolioService,
	createMockRbacService,
	createMockTeamService,
	levelsFollowingTheTerms,
} from "./MockApiServiceProvider";
import {
	aTerminologyServiceAnswering,
	theTermsAnswer,
} from "./ReportPrintTestKit";
import {
	ALL_FOUR_METRICS,
	anOfferedMetric,
	aReportsApi,
	defaultTerms,
	type ReportsApiMock,
} from "./ReportsTestKit";

/**
 * Every report in one place, created and removed in bulk, from the reader's side: the Reports page with its
 * table, its selection and its toolbar, the wizard that creates one report for several Teams and Portfolios, the
 * result and removal dialogs, and one PDF of several reports. The server is stood in for at the report service;
 * permissions, the licence and the instance's terms come from their own services as they do in the app.
 */

/** The instance's day every example is set on. */
export const TODAY = "2026-10-27";

export interface Owner {
	readonly level: number;
	readonly id: number;
	readonly name: string;
}

export const ZENITH: Owner = { level: 1, id: 21, name: "Zenith" };
export const GRAVITY: Owner = { level: 1, id: 22, name: "Gravity" };
export const EQUINOX: Owner = { level: 1, id: 23, name: "Equinox" };
export const VOYAGER: Owner = { level: 1, id: 24, name: "Voyager" };
export const PULSAR: Owner = { level: 1, id: 25, name: "Pulsar" };
export const LIGHTSPEED_TEAM: Owner = {
	level: 1,
	id: 26,
	name: "Lightspeed",
};
export const OCEAN_EXPLORER: Owner = {
	level: 2,
	id: 31,
	name: "Ocean Explorer",
};
export const APOLLO_PORTFOLIO: Owner = {
	level: 2,
	id: 32,
	name: "Apollo",
};
export const NEUROLINK_CITY: Owner = {
	level: 2,
	id: 33,
	name: "NeuroLink City",
};

/** Units on the level above the level above the Teams. */
export const ANDROMEDA: Owner = { level: 3, id: 41, name: "Andromeda" };
export const CASSIOPEIA: Owner = { level: 3, id: 42, name: "Cassiopeia" };

/** A structure of three levels whose units carry their own words, none of them the Team or Portfolio term. */
export const SQUADS = "Squads";
export const TRIBES = "Tribes";
export const DIVISIONS = "Divisions";
const levelNamed = (
	level: number,
	unitSingular: string,
	unitPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular: "Work Item",
	itemPlural: "Work Items",
});
/** Handed over in no particular order, as the server may send them. */
export const THREE_LEVELS: readonly ILevel[] = [
	levelNamed(2, "Tribe", TRIBES),
	levelNamed(1, "Squad", SQUADS),
	levelNamed(3, "Division", DIVISIONS),
];

/** As many owners of one level as asked for, named Crew 01.. for Teams and Fleet 01.. for units above them. */
export const manyOwners = (level: number, count: number): Owner[] =>
	Array.from({ length: count }, (_, index) => ({
		level,
		id: (level === TEAM_LEVEL ? 300 : 500) + index,
		name: `${level === TEAM_LEVEL ? "Crew" : "Fleet"} ${String(index + 1).padStart(2, "0")}`,
	}));

const NAMED_OWNERS: readonly Owner[] = [
	ZENITH,
	GRAVITY,
	EQUINOX,
	VOYAGER,
	PULSAR,
	LIGHTSPEED_TEAM,
	OCEAN_EXPLORER,
	APOLLO_PORTFOLIO,
	NEUROLINK_CITY,
];

/** The name an owner is read under, such as when its report is printed; one no scenario names reads as its id. */
const nameOf = (isLeaf: boolean, id: number): string =>
	NAMED_OWNERS.find(
		(owner) => (owner.level === TEAM_LEVEL) === isLeaf && owner.id === id,
	)?.name ?? `unit ${id}`;

export const QUARTER = "Quarter vs qtr";
export const MONTH = "Month vs month";

// User-facing copy, pinned word for word.
export const REPORTS = "Reports";
export const CREATE_REPORTS = "Create reports";
export const EMPTY = `Reports are created on a Team's or Portfolio's Reports tab, or here with ${CREATE_REPORTS}.`;
export const EVERY_REPORT_COULD_NOT_LOAD = "The reports couldn't be loaded.";
export const RETRY = "Retry";
export const FILTER = "Filter: name / owner / type";
export const removeButton = (count: number) => `Remove (${count})`;
export const exportButton = (count: number) => `Export PDF (${count})`;
export const selectedCount = (count: number) => `${count} selected`;
export const AT_MOST_50 = "Pick at most 50 reports.";
export const PERMISSIONS_COULD_NOT_LOAD =
	"Your permissions couldn't be loaded. Reload the page to try again.";
export const notAdminOfSome = (notAdmin: number, selected: number) =>
	`${notAdmin} of the ${selected} selected reports ${notAdmin === 1 ? "is" : "are"} on a Team or Portfolio you are not Admin of.`;
export const NOT_ADMIN_OF_ANY = "You are not Admin of any Team or Portfolio.";
export const OWNER_STEP = "Step 4 of 4 — Who gets this report?";
export const TEAMS_GROUP = "Teams";
export const PORTFOLIOS_GROUP = "Portfolios";
export const selectAllOf = (group: string) => `Select all ${group}`;
export const keptHistoryStarts = (keptSince: string, thenStarts: string) =>
	`Kept history starts ${keptSince}; Then starts ${thenStarts}.`;
export const openSettingsOf = (name: string) => `Open ${name} settings`;
export const ONLY_ADMIN_OWNERS = "Only the units you are Admin of are listed.";
export const createCount = (count: number) =>
	count === 1 ? "Create 1 report" : `Create ${count} reports`;
export const OWNERS_COULD_NOT_LOAD =
	"Your Teams and Portfolios couldn't be loaded.";
export const OWNERS_LOADING = "Loading your Teams and Portfolios";
export const creating = (count: number) => `Creating ${count} reports…`;
export const createdHeadline = (created: number, notCreated: number) =>
	`${created} ${created === 1 ? "report" : "reports"} created, ${notCreated} not created`;
export const CREATED = "Created";
export const OPEN = "Open";
export const DONE = "Done";
export const NOT_CONFIRMED_CREATED =
	"It could not be confirmed which reports were created.";
export const GO_TO_REPORTS = "Go to Reports";
export const NOT_CONFIRMED_REMOVED =
	"It could not be confirmed which reports were removed.";
export const LOST_FOR_GOOD_WARNING =
	"1 of them has a Then that can no longer be rebuilt from the kept history; removing it loses it for good.";
export const CANCEL = "Cancel";
export const removeCount = (count: number) => `Remove ${count} reports`;
export const removedHeadline = (count: number) => `${count} reports removed`;
export const NO_PDF_WAS_MADE = "No PDF was made";
export const couldNotLoadTheReportOf = (owner: Owner, reportName: string) =>
	`${kindWordOf(owner)} ${owner.name}'s report "${reportName}" couldn't be loaded.`;
export const LEAVE_IT_OUT = "Leave it out";
export const PART_OF_THE_PAGE_FAILED =
	"Part of the page couldn't be loaded, so no PDF was made.";
export const THEN_PRESETS = ["30 days", "90 days", "180 days", "Custom"];
/** The existing Premium tooltip (`LicenseTooltip`), word for word up to the link's end. */
export const PREMIUM_LICENSE_TOOLTIP =
	/^This feature requires a premium license\./;
export const OWNERS_AT_MOST_50 = "Pick at most 50.";
export const OPTIONS_COULD_NOT_LOAD = "What a report needs couldn't be loaded.";
export const NOTHING_SELECTED_TO_EXPORT = "Select at least one report.";
export const DELETE = "Delete";

/** The reason lines of a bulk result, word for word. */
export const notCreatedBecause = {
	notAdmin: (owner: Owner) =>
		`Not created: you are no longer Admin of ${owner.name}.`,
	ownerGone: (owner: Owner) => `Not created: ${owner.name} no longer exists.`,
	capReached: (owner: Owner) =>
		`Not created: ${owner.name} already has its one Then & Now report; Premium lifts this limit.`,
	historyTooShort: (keptSince: string) =>
		`Not created: its kept history starts ${keptSince}. Keep more history under Closed Items Cutoff in its settings.`,
	notSaved: () => "Not created: it couldn't be saved. Try again.",
};
export const notRemovedBecause = {
	notAdmin: (owner: Owner) =>
		`Not removed: you are no longer Admin of ${owner.name}.`,
};

const kindWordOf = (owner: Owner) =>
	owner.level === TEAM_LEVEL ? defaultTerms.team : defaultTerms.portfolio;

/** What the Owner cell shows: the name alone, as the link to the owner, with no icon beside it. */
export const ownerCellOf = (owner: Owner) => owner.name;

/** How the Owner link is announced: its name, then its kind in the instance's words. */
export const ownerLinkNameOf = (owner: Owner) =>
	`${owner.name}, ${kindWordOf(owner)}`;

/** One line of the removal confirmation: the report, then its owner. */
export const confirmLineOf = (reportName: string, owner: Owner) =>
	`${reportName} — ${owner.name}`;

// --- What the server answers ---

let nextReportId = 900;

export const aReportOn = (
	owner: Owner,
	name: string = QUARTER,
	overrides: Partial<IReportAcrossOwners> = {},
): IReportAcrossOwners => ({
	id: nextReportId++,
	name,
	templateKey: "then-and-now",
	ownerLevel: owner.level,
	ownerId: owner.id,
	ownerName: owner.name,
	createdOn: `${TODAY}T09:00:00Z`,
	thenAndNow: { thenRebuildable: true },
	...overrides,
});

export const everyReport = (
	...reports: IReportAcrossOwners[]
): IReportsAcrossOwners => ({ reports });

/** As many reports as the ceiling allows plus `beyond`, all on one owner, so select-all crosses it. */
export const moreReportsThanTheCeiling = (owner: Owner, beyond = 1) =>
	everyReport(
		...Array.from({ length: 50 + beyond }, (_, index) =>
			aReportOn(owner, `Report ${index + 1}`),
		),
	);

export const anOwnerToCreateOn = (
	owner: Owner,
	earliestStart: string | null = null,
): IReportCreationOwner => ({
	ownerLevel: owner.level,
	ownerId: owner.id,
	ownerName: owner.name,
	earliestStart,
});

export const creationOptionsFor = (
	...owners: IReportCreationOwner[]
): IReportCreationOptions => ({
	today: TODAY,
	minimumLengthDays: 14,
	templates: [
		{
			templateKey: "then-and-now",
			metricKeysByRole: {
				leaf: ["cycle-time", "throughput", "wip", "work-item-age"],
				upper: ["cycle-time", "throughput", "wip", "work-item-age"],
			},
			metrics: ALL_FOUR_METRICS.map(anOfferedMetric),
		},
	],
	owners,
});

export const created = (
	owner: Owner,
	reportId: number,
): IReportCreationOutcome => ({
	ownerLevel: owner.level,
	ownerId: owner.id,
	ownerName: owner.name,
	status: "created",
	reportId,
});

export const notCreated = (
	owner: Owner,
	code: string,
	earliestStart?: string,
): IReportCreationOutcome => ({
	ownerLevel: owner.level,
	ownerId: owner.id,
	ownerName: owner.name,
	status: "notCreated",
	code,
	...(earliestStart === undefined ? {} : { earliestStart }),
});

export const removed = (
	reportId: number,
	code?: string,
): IReportRemovalOutcome => ({
	reportId,
	status: "removed",
	...(code === undefined ? {} : { code }),
});

export const notRemoved = (
	reportId: number,
	code: string,
): IReportRemovalOutcome => ({ reportId, status: "notRemoved", code });

/** An answer that never arrives, so the page can be seen while it waits. */
export const neverAnswered = (): Promise<never> =>
	new Promise<never>(() => undefined);

// --- Who is looking, and on what licence ---

export type Permissions =
	| { readonly adminOf: readonly Owner[] }
	| "rolesNotEnforced"
	| "loading"
	| "failing"
	| { readonly answeredBy: () => Promise<PermissionsSummary> };

export type Licence = "premium" | "community";

type PermissionsSummary = ReturnType<typeof summaryOf>;

/** What the permissions say about a reader who is Admin of exactly these owners. */
export const permissionsOfAdminOf = (
	adminOf: readonly Owner[],
): PermissionsSummary => summaryOf({ adminOf });

function summaryOf(
	permissions: { readonly adminOf: readonly Owner[] } | "rolesNotEnforced",
) {
	return permissions === "rolesNotEnforced"
		? {
				isRbacEnabled: false,
				isSystemAdmin: false,
				canCreateTeam: true,
				canCreatePortfolio: true,
				adminTeamIds: [],
				adminPortfolioIds: [],
			}
		: {
				isRbacEnabled: true,
				isSystemAdmin: false,
				canCreateTeam: false,
				canCreatePortfolio: false,
				adminTeamIds: permissions.adminOf
					.filter((owner) => owner.level === TEAM_LEVEL)
					.map((owner) => owner.id),
				adminPortfolioIds: permissions.adminOf
					.filter((owner) => owner.level !== TEAM_LEVEL)
					.map((owner) => owner.id),
			};
}

const licenceStatusOf = (licence: Licence): ILicenseStatus => ({
	hasLicense: licence === "premium",
	isValid: licence === "premium",
	canUsePremiumFeatures: licence === "premium",
});

// --- The structure ---

/** The two levels every installation starts with, named in the instance's words for Teams and Portfolios. */
const theTwoStartingLevelsIn = (terms: Record<string, string>): ILevel[] => [
	{
		level: TEAM_LEVEL,
		ordinal: 1,
		unitSingular: terms[TERMINOLOGY_KEYS.TEAM] ?? "Team",
		unitPlural: terms[TERMINOLOGY_KEYS.TEAMS] ?? "Teams",
		itemSingular: "Work Item",
		itemPlural: "Work Items",
	},
	{
		level: TEAM_LEVEL + 1,
		ordinal: 2,
		unitSingular: terms[TERMINOLOGY_KEYS.PORTFOLIO] ?? "Portfolio",
		unitPlural: terms[TERMINOLOGY_KEYS.PORTFOLIOS] ?? "Portfolios",
		itemSingular: "Feature",
		itemPlural: "Features",
	},
];

const levelServiceAnswering = (levels: StructureLevels) => {
	const getLevels = vi.fn((): Promise<ILevel[]> => {
		if (levels === "loading") return neverAnswered();
		if ("answeredBy" in levels) return levels.answeredBy();
		return Promise.resolve([...levels]);
	});
	return { ...levelsFollowingTheTerms(), getLevels };
};

// --- The page ---

/** The structure's levels as the page reads them: an answer, never an answer, or answered by the given call each time. */
export type StructureLevels =
	| readonly ILevel[]
	| "loading"
	| { readonly answeredBy: () => Promise<ILevel[]> };

export interface ReportsPageScene {
	/** The levels of the structure; by default the two levels every installation starts with, in the instance's words. */
	readonly levels?: StructureLevels;
	readonly reportsApi?: ReportsApiMock;
	readonly permissions?: Permissions;
	readonly licence?: Licence;
	readonly usageDataService?: IUsageDataService;
	readonly startAt?: string;
	/** The instance's words, when a scenario renames one. */
	readonly terms?: Record<string, string>;
}

const WhereTheReaderIs = () => (
	<output aria-label="where the reader is" data-path={useLocation().pathname} />
);

export const whereTheReaderIs = (): string =>
	screen.getByLabelText("where the reader is").dataset.path ?? "";

const ThisBrowsersUsageDataAnswer: React.FC = () => {
	const consent = useUsageDataConsentIfKnown();
	return (
		<output
			aria-label="this browser's usage data answer"
			data-state={consent?.indicatorState ?? "none"}
		/>
	);
};

export const thisBrowsersUsageDataAnswer = (): string =>
	screen.getByLabelText("this browser's usage data answer").dataset.state ??
	"none";

export const renderTheReportsPage = (
	scene: ReportsPageScene = {},
): RenderResult & {
	user: ReturnType<typeof userEvent.setup>;
	reportsApi: ReportsApiMock;
	queryClient: QueryClient;
} => {
	const reportsApi = scene.reportsApi ?? aReportsApi();
	const permissions = scene.permissions ?? {
		adminOf: [
			ZENITH,
			GRAVITY,
			OCEAN_EXPLORER,
			APOLLO_PORTFOLIO,
			NEUROLINK_CITY,
		],
	};
	const rbacService = createMockRbacService();
	rbacService.getAuthorizationSummary = vi.fn(() => {
		if (permissions === "loading") return neverAnswered();
		if (permissions === "failing")
			return Promise.reject(new Error("the network dropped"));
		if (typeof permissions === "object" && "answeredBy" in permissions)
			return permissions.answeredBy();
		return Promise.resolve(summaryOf(permissions));
	});
	const licensingService = createMockLicensingService();
	licensingService.getLicenseStatus = vi
		.fn()
		.mockResolvedValue(licenceStatusOf(scene.licence ?? "premium"));
	const services = createMockApiServiceContext({
		levelService: levelServiceAnswering(
			scene.levels ?? theTwoStartingLevelsIn(scene.terms ?? defaultTerms),
		),
		reportsApi,
		rbacService,
		licensingService,
		teamService: {
			...createMockTeamService(),
			getTeam: vi.fn((id: number) =>
				Promise.resolve(
					Team.fromParsed(TeamSchema.parse({ id, name: nameOf(true, id) })),
				),
			),
		},
		portfolioService: {
			...createMockPortfolioService(),
			getPortfolio: vi.fn((id: number) =>
				Promise.resolve(
					Portfolio.fromParsed(
						PortfolioSchema.parse({ id, name: nameOf(false, id) }),
					),
				),
			),
		},
		terminologyService: aTerminologyServiceAnswering(
			Promise.resolve(theTermsAnswer(scene.terms ?? defaultTerms)),
		),
		...(scene.usageDataService === undefined
			? {}
			: { usageDataService: scene.usageDataService }),
	});
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});

	// Mounted bare, as App.tsx mounts the route: the page must bring its own error snackbar.
	const app = (
		<>
			<Routes>
				<Route path="/reports" element={<ReportsPage />} />
				<Route path="*" element={<p>somewhere else</p>} />
			</Routes>
			<WhereTheReaderIs />
		</>
	);

	const rendered = render(
		<QueryClientProvider client={queryClient}>
			<MemoryRouter initialEntries={[scene.startAt ?? "/reports"]}>
				<ApiServiceContext.Provider value={services}>
					<TerminologyProvider>
						{scene.usageDataService === undefined ? (
							app
						) : (
							<UsageDataConsentProvider>
								{app}
								<ThisBrowsersUsageDataAnswer />
							</UsageDataConsentProvider>
						)}
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</QueryClientProvider>,
	);

	return { ...rendered, user: userEvent.setup(), reportsApi, queryClient };
};

// --- Reading the page ---

/** The table once its rows have arrived; the page marks it ready only then. */
export const theReportsTable = async (): Promise<HTMLElement> => {
	const table = await screen.findByTestId("all-reports");
	await waitFor(() => {
		if (table.dataset.widgetStatus !== "ready") {
			throw new Error("the reports are still on their way");
		}
	});
	return table;
};

export const rowOf = (reportName: string, owner: Owner): HTMLElement => {
	const row = screen.getAllByRole("row").find(
		(candidate) =>
			within(candidate).queryByRole("link", { name: reportName }) !== null &&
			within(candidate).queryByRole("link", {
				name: ownerLinkNameOf(owner),
			}) !== null,
	);
	if (row === undefined) {
		throw new Error(`no row for "${reportName}" on ${ownerLinkNameOf(owner)}`);
	}
	return row;
};

export const selectTheRowOf = async (
	user: ReturnType<typeof userEvent.setup>,
	reportName: string,
	owner: Owner,
) => user.click(within(rowOf(reportName, owner)).getByRole("checkbox"));

export const theReportNamesListed = (): string[] =>
	screen
		.getAllByRole("row")
		.slice(1)
		.map(
			(row) => within(row).queryAllByRole("link")[0]?.textContent?.trim() ?? "",
		);

/** Presses Create reports once the licence and the viewer's roles have arrived and enabled it. */
export const pressCreateReports = async (
	user: ReturnType<typeof userEvent.setup>,
) => {
	const createReports = await screen.findByRole("button", {
		name: CREATE_REPORTS,
	});
	await waitFor(() => expect(createReports).toBeEnabled());
	await user.click(createReports);
};

/** Opens the wizard and walks it to the owner step with the given Then window chosen. */
export const toTheOwnerStep = async (
	user: ReturnType<typeof userEvent.setup>,
	options: { thenPreset?: string } = {},
) => {
	await pressCreateReports(user);
	await fromTheTypeStepToTheOwnerStep(user, options);
};

/** Walks an open wizard from its Type step to the owner step with the given Then window chosen. */
export const fromTheTypeStepToTheOwnerStep = async (
	user: ReturnType<typeof userEvent.setup>,
	{ thenPreset = "90 days" }: { thenPreset?: string } = {},
) => {
	// The Then presets are one Next further on from the Type step.
	await user.click(await screen.findByRole("button", { name: "Next" }));
	await user.click(await screen.findByRole("button", { name: thenPreset }));
	await nextUntil(user, () => screen.queryByText(OWNER_STEP) !== null);
};

/** Presses Next, one step at a time, until the wizard shows what the test is waiting for. */
export const nextUntil = async (
	user: ReturnType<typeof userEvent.setup>,
	reached: () => boolean,
): Promise<void> => {
	if (reached()) return;
	await user.click(screen.getByRole("button", { name: "Next" }));
	return nextUntil(user, reached);
};

export const pickOwner = async (
	user: ReturnType<typeof userEvent.setup>,
	owner: Owner,
) => user.click(screen.getByRole("checkbox", { name: owner.name }));

/** The headings of the owner step's groups, in the order the step shows them. */
export const theOwnerGroups = (): (string | null)[] =>
	screen.getAllByRole("group").map((group) => group.getAttribute("aria-label"));

/** The names of the units a group lists, in its order. */
export const theUnitsListedUnder = (heading: string): (string | null)[] =>
	within(screen.getByRole("group", { name: heading }))
		.getAllByRole("checkbox")
		.map((box) => box.getAttribute("aria-label"));

/** Icons shown beside an owner's name, leaving out those that only decorate a button or a link. */
export const iconsBesideTheOwnerIn = (element: HTMLElement): Element[] =>
	[...element.querySelectorAll("svg")].filter(
		(icon) => icon.closest("button, a") === null,
	);
