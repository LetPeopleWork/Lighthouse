import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import UpdateAllButton from "../../components/App/Header/UpdateAllButton";
import type { ILevel } from "../../models/Levels/Level";
import { Team } from "../../models/Team/Team";
import type { IApiServiceContext } from "../../services/Api/ApiServiceContext";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../services/TerminologyContext";
import {
	anOwnerToCreateOn,
	aReportOn,
	creationOptionsFor,
	everyReport,
	GRAVITY,
	renderTheReportsPage,
	toTheOwnerStep,
} from "../../tests/BulkReportsTestKit";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockLicensingService,
	createMockOrganisationApi,
	createMockRbacService,
	createMockUnitService,
	createMockUpdateSubscriptionService,
} from "../../tests/MockApiServiceProvider";
import { createMockConnectionList } from "../../tests/mockConnectionList";
import { aReportsApi, defaultTerms } from "../../tests/ReportsTestKit";
import DatabaseManagementSettings from "../Settings/DatabaseManagement/DatabaseManagementSettings";
import DemoDataSettings from "../Settings/DemoData/DemoDataSettings";
import RbacSettings from "../Settings/Rbac/RbacSettings";
import OverviewDashboard from "./OverviewDashboard";

// Plurals that are not the singular with an "s", so a word put together in a text is caught.
const aLevel = (
	level: number,
	unitSingular: string,
	unitPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular: "Goal",
	itemPlural: "Goals",
	unitCount: 1,
});

const PARTY = aLevel(1, "Party", "Parties");
const FAMILY = aLevel(2, "Family", "Families");
const STRATEGY = aLevel(3, "Strategy", "Strategies");

// The words of the two lowest levels are also the organisation's Terminology.
const THE_TERMS: Record<string, string> = {
	...defaultTerms,
	team: "Party",
	teams: "Parties",
	portfolio: "Family",
	portfolios: "Families",
	refinement: "Refinement",
};

/** What the page learns about the levels: three of them, the lowest alone, a failed read, or no answer yet. */
type Structure = "three" | "one" | "unread" | "loading";

const LEVELS_OF = {
	three: [PARTY, FAMILY, STRATEGY],
	one: [PARTY],
};

const readLevels = (structure: Structure): Promise<ILevel[]> => {
	if (structure === "loading") return new Promise<never>(() => {});
	return structure === "unread"
		? Promise.reject(new Error("The levels could not be read"))
		: Promise.resolve(LEVELS_OF[structure]);
};

const theServices = (structure: Structure) => {
	const levelService = createMockLevelService();
	levelService.getLevels = vi.fn(() => readLevels(structure));
	const terminologyService = createMockOrganisationApi();
	vi.mocked(terminologyService.getTerminology).mockResolvedValue(
		Object.entries(THE_TERMS).map(([key, value], index) => ({
			id: index + 1,
			key,
			value,
			defaultValue: value,
			description: "",
		})),
	);
	const licensingService = createMockLicensingService();
	const updateSubscriptionService = createMockUpdateSubscriptionService();
	updateSubscriptionService.subscribeToAllUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.unsubscribeFromAllUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	updateSubscriptionService.getGlobalUpdateStatus = vi
		.fn()
		.mockResolvedValue({ hasActiveUpdates: false, activeCount: 0 });
	const unitService = createMockUnitService();
	unitService.listUnits = vi.fn().mockResolvedValue([]);
	return {
		...createMockApiServiceContext({
			levelService,
			organisationApi: terminologyService,
			licensingService,
			rbacService: createMockRbacService(),
			updateSubscriptionService,
		}),
		unitService,
	};
};

const licensed = (services: IApiServiceContext, premium: boolean) => {
	services.licensingService.getLicenseStatus = vi.fn().mockResolvedValue({
		hasLicense: premium,
		isValid: premium,
		canUsePremiumFeatures: premium,
	});
};

const show = (services: IApiServiceContext, ui: ReactNode) => {
	const queries = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	render(
		<QueryClientProvider client={queries}>
			<MemoryRouter>
				<ApiServiceContext.Provider value={services}>
					<TerminologyProvider>{ui}</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</QueryClientProvider>,
	);
	return userEvent.setup();
};

const reads = (element: () => Element | null | undefined, sentence: string) =>
	waitFor(() => expect(element()?.textContent).toBe(sentence));

const isCalled = (element: () => Element | null | undefined, name: string) =>
	waitFor(() => expect(element()?.getAttribute("aria-label")).toBe(name));

describe("Update all names every level of the organisation", () => {
	const showTheButton = (structure: Structure, premium: boolean) => {
		const services = theServices(structure);
		licensed(services, premium);
		const user = show(services, <UpdateAllButton />);
		return { user, button: () => screen.getByTestId("update-all-button") };
	};

	it.each([
		["three", "Update All Parties, Families and Strategies"],
		["one", "Update All Parties"],
		["unread", "Update All"],
		["loading", "Update All"],
	] as const)(
		"as button and tooltip, with levels %s",
		async (structure, name) => {
			const { button } = showTheButton(structure, true);

			await isCalled(button, name);
			await isCalled(() => button().parentElement, name);
		},
	);

	it.each([
		["three", "update all parties, families and strategies"],
		["one", "update all parties"],
		["unread", "use Update All"],
	] as const)(
		"in its Premium hint, with levels %s",
		async (structure, what) => {
			const { user, button } = showTheButton(structure, false);

			await user.hover(button().parentElement as HTMLElement);

			await reads(
				() => screen.queryByRole("tooltip"),
				`This feature requires a premium license. Please obtain a premium license to ${what}.`,
			);
		},
	);
});

describe("The overview without access names every level of the organisation", () => {
	it.each([
		["three", "any parties, families or strategies"],
		["one", "any parties"],
		["unread", "anything here"],
	] as const)("with levels %s", async (structure, what) => {
		const services = theServices(structure);
		services.rbacService.getAuthorizationSummary = vi.fn().mockResolvedValue({
			isRbacEnabled: true,
			isSystemAdmin: false,
			canCreateTeam: false,
			canCreatePortfolio: false,
		});
		const connectionsApi = createMockConnectionList();
		connectionsApi.getConnections = vi.fn().mockResolvedValue([]);
		show({ ...services, connectionsApi }, <OverviewDashboard />);

		await reads(
			() => screen.queryByTestId("rbac-no-access-alert"),
			`You currently do not have access to ${what}. Contact a System Admin to request access.`,
		);
	});
});

describe("The onboarding step above the leaf units words its level", () => {
	it.each(["three", "unread"] as const)(
		"with the level's own plural, with levels %s",
		async (structure) => {
			const services = theServices(structure);
			services.unitService.listUnits = vi.fn(async (level: number) =>
				level === 1
					? [Object.assign(new Team(), { id: 1, name: "Payments" })]
					: [],
			) as unknown as IApiServiceContext["unitService"]["listUnits"];
			show(
				{ ...services, connectionsApi: createMockConnectionList() },
				<OverviewDashboard />,
			);

			await waitFor(() =>
				expect(screen.getByTestId("onboarding-stepper")).toHaveTextContent(
					"Group Parties into a Family for metrics and continuous forecasting on that level.",
				),
			);
		},
	);

	it("names the two lowest levels at once while the levels load and there is no unit yet", async () => {
		const services = theServices("loading");
		show(
			{ ...services, connectionsApi: createMockConnectionList() },
			<OverviewDashboard />,
		);

		await waitFor(() => {
			const panel = screen.getByTestId("onboarding-stepper");
			expect(panel).toHaveTextContent("Add Party");
			expect(panel).toHaveTextContent("Add Family");
		});
	});
});

describe("The access page names every level of the organisation", () => {
	it.each([
		[
			"three",
			"every Party, Family and Strategy",
			"All Parties, Families and Strategies",
		],
		["one", "every Party", "All Parties"],
		["unread", "everything", "All Units"],
	] as const)("with levels %s", async (structure, whatCanBeRead, allOfThem) => {
		const services = theServices(structure);
		services.authService = {
			getCurrentUserProfile: vi.fn().mockResolvedValue({ subject: "me" }),
		} as unknown as IApiServiceContext["authService"];
		services.rbacService.getStatus = vi.fn().mockResolvedValue({
			enabled: true,
			premiumGateSatisfied: true,
			hasSystemAdmin: true,
			hasEmergencyAdminConfigured: false,
			readyForEnablement: true,
		});
		services.rbacService.getUsers = vi.fn().mockResolvedValue([]);
		services.rbacService.getGroupMappings = vi.fn().mockResolvedValue([
			{
				id: 1,
				groupValue: "readers",
				role: "Viewer",
				scopeType: "AllUnits",
				scopeId: null,
			},
		]);
		services.rbacService.getEveryoneSignedIn = vi
			.fn()
			.mockResolvedValue({ everyoneCanView: false, concurrencyToken: "1" });
		const user = show(services, <RbacSettings />);

		const row = (await screen.findByText("readers")).closest(
			"tr",
		) as HTMLElement;
		await reads(() => within(row).queryByText(/^All /), allOfThem);

		await user.click(await screen.findByRole("switch", { hidden: true }));
		await reads(
			() => screen.getByRole("dialog").querySelector("p"),
			`Everyone who can sign in, now and later, can read ${whatCanBeRead}, and can vote and comment on Refinement.`,
		);
	});
});

describe("The reports pages name every level of the organisation", () => {
	const showTheReports = (
		structure: Exclude<Structure, "loading">,
		scene: Parameters<typeof renderTheReportsPage>[0] = {},
	) =>
		renderTheReportsPage({
			terms: THE_TERMS,
			levels:
				structure === "unread"
					? { answeredBy: () => readLevels(structure) }
					: LEVELS_OF[structure],
			...scene,
		});

	// A report type and a unit to create it on, so the wizard can be walked to the step that lists the owners.
	const aServerThatCanCreate = () =>
		aReportsApi({
			getCreationOptions: vi
				.fn()
				.mockResolvedValue(creationOptionsFor(anOwnerToCreateOn(GRAVITY))),
		});

	const createReports = () =>
		screen.queryByRole("button", { name: "Create reports" });

	it.each([
		[
			"three",
			"a Party's, Family's or Strategy's",
			"any Party, Family or Strategy",
		],
		["unread", "a Unit's", "any Unit"],
	] as const)(
		"with no report and no unit of the reader's own, with levels %s",
		async (structure, whoseTab, anyOfThem) => {
			showTheReports(structure, { permissions: { adminOf: [] } });

			await reads(
				() => screen.queryByText(/^Reports are created on/),
				`Reports are created on ${whoseTab} Reports tab, or here with Create reports.`,
			);
			await isCalled(
				() => createReports()?.parentElement,
				`You are not Admin of ${anyOfThem}.`,
			);
		},
	);

	it("names only the one level there is when the reader has no unit of their own", async () => {
		showTheReports("one", { permissions: { adminOf: [] } });

		await isCalled(
			() => createReports()?.parentElement,
			"You are not Admin of any Party.",
		);
	});

	it.each([
		["three", "a Party, Family or Strategy"],
		["unread", "a Unit"],
	] as const)(
		"when Remove is held back, with levels %s",
		async (structure, aUnit) => {
			const { user } = showTheReports(structure, {
				permissions: { adminOf: [] },
				reportsApi: aReportsApi({
					getAllReports: vi
						.fn()
						.mockResolvedValue(everyReport(aReportOn(GRAVITY))),
				}),
			});

			await user.click(
				await screen.findByRole("checkbox", { name: /^Select row/ }),
			);

			await isCalled(
				() => screen.getByRole("button", { name: "Remove (1)" }).parentElement,
				`1 of the 1 selected reports is on ${aUnit} you are not Admin of.`,
			);
		},
	);

	it.each([
		["three", "Parties, Families and Strategies"],
		["unread", "Units"],
	] as const)(
		"when the owners cannot be loaded, with levels %s",
		async (structure, yours) => {
			const { user } = showTheReports(structure, {
				permissions: structure === "three" ? "failing" : "rolesNotEnforced",
				reportsApi: aServerThatCanCreate(),
			});

			await toTheOwnerStep(user);

			await reads(
				() => screen.queryByRole("alert"),
				`Your ${yours} couldn't be loaded.`,
			);
		},
	);

	it("while the owners are on their way because the levels are", async () => {
		const { user } = showTheReports("three", {
			levels: "loading",
			permissions: "rolesNotEnforced",
			reportsApi: aServerThatCanCreate(),
		});

		await toTheOwnerStep(user);

		await isCalled(
			() => within(screen.getByRole("dialog")).queryByRole("progressbar"),
			"Loading your Units",
		);
	});
});

const EMPTIED =
	"The application will restart to recreate an empty database. This action cannot be undone.";

describe("The warning before all data is deleted names every level of the organisation", () => {
	it.each([
		["three", "parties, families, strategies, forecasts, and configuration"],
		["one", "parties, forecasts, and configuration"],
		["unread", "forecasts and configuration"],
	] as const)("with levels %s", async (structure, what) => {
		const services = theServices(structure);
		services.databaseManagementService = {
			getStatus: vi.fn().mockResolvedValue({
				provider: "sqlite",
				isOperationBlocked: false,
				blockedReason: null,
				isToolingAvailable: true,
				toolingGuidanceMessage: null,
				toolingGuidanceUrl: null,
				activeOperation: null,
			}),
		} as unknown as IApiServiceContext["databaseManagementService"];
		const user = show(services, <DatabaseManagementSettings />);

		await user.click(await screen.findByTestId("clear-button"));

		await reads(
			() => screen.getByRole("dialog").querySelector("p"),
			`This will permanently delete all data including ${what}. ${EMPTIED}`,
		);
	});
});

describe("The warnings before demo data replaces everything name every level of the organisation", () => {
	it.each([
		["three", "parties, families and strategies"],
		["one", "parties"],
		["unread", "data"],
	] as const)("with levels %s", async (structure, everything) => {
		const services = theServices(structure);
		licensed(services, true);
		services.demoDataService = {
			getAvailableScenarios: vi.fn().mockResolvedValue([
				{
					id: "one",
					title: "A scenario",
					description: "",
					isPremium: false,
				},
			]),
			loadScenario: vi.fn(),
		} as unknown as IApiServiceContext["demoDataService"];
		const user = show(services, <DemoDataSettings />);

		await reads(
			() => screen.queryByText(/^Important: Loading demo data/),
			`Important: Loading demo data will remove all existing ${everything}!`,
		);

		await user.click(
			await screen.findByRole("button", { name: "Load Scenario" }),
		);

		await reads(
			() => screen.queryByText(/This action will permanently delete/),
			`⚠️ This action will permanently delete all existing ${everything}!`,
		);
	});
});
