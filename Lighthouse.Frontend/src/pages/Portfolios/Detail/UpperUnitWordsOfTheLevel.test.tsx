import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	act,
	renderHook,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { ReactNode } from "react";
import { MemoryRouter, Route, Routes } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import ActivitySection from "../../../components/App/Header/TaskManager/ActivitySection";
import FeatureMoveMenu from "../../../components/Common/FeatureListDataGrid/FeatureMoveMenu";
import { useScopedAccess } from "../../../hooks/useScopedAccess";
import type { IFeature } from "../../../models/Feature";
import type { FeatureMoveGate } from "../../../models/FeatureOrdering";
import type { ILevel } from "../../../models/Levels/Level";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { Team } from "../../../models/Team/Team";
import type { ITerminology } from "../../../models/Terminology";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import type { IUpdateTask } from "../../../services/UpdateSubscriptionService";
import {
	aFeatureServiceAnswering,
	aList,
	stubTheScreenSizeTheGridAsksFor,
} from "../../../tests/FeatureListTestKit";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockLicensingService,
	createMockOptionalFeatureService,
	createMockPortfolioService,
	createMockRbacService,
	createMockTeamService,
	createMockTerminologyService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import LeafUnitDetail from "../../Teams/Detail/LeafUnitDetail";
import EditUpperUnit from "../Edit/EditUpperUnit";
import UpperUnitDetail from "./UpperUnitDetail";

// What is read on the leaf unit's page is its header and its notice, not the views below them.
vi.mock("../../Teams/Detail/LeafUnitFeaturesView", () => ({
	default: () => <div data-testid="leaf-unit-items" />,
}));

const aLevel = (
	level: number,
	unitSingular: string,
	unitPlural: string,
	itemSingular: string,
	itemPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular,
	itemPlural,
	unitCount: 1,
});

const THE_LEVELS = [
	aLevel(1, "Crew", "Crews", "Story", "Stories"),
	aLevel(2, "Programme", "Programmes", "Epic", "Epics"),
	aLevel(3, "Strategy", "Strategies", "Goal", "Goals"),
];

// The words of the two lowest levels are also the organisation's Terminology.
const THE_TERMINOLOGY: ITerminology[] = [
	["team", "Crew"],
	["teams", "Crews"],
	["portfolio", "Programme"],
	["portfolios", "Programmes"],
	["workItem", "Story"],
	["workItems", "Stories"],
	["feature", "Epic"],
	["features", "Epics"],
].map(([key, value], index) => ({
	id: index + 1,
	key,
	value,
	defaultValue: value,
	description: "",
}));

type LevelsAnswer = "read" | "loading" | "failed";

const theServices = (levels: LevelsAnswer = "read") => {
	const levelService = createMockLevelService();
	const answers: Record<LevelsAnswer, () => Promise<ILevel[]>> = {
		read: () => Promise.resolve(THE_LEVELS),
		loading: () => new Promise<ILevel[]>(() => {}),
		failed: () => Promise.reject(new Error("The levels could not be read")),
	};
	vi.mocked(levelService.getLevels).mockImplementation(answers[levels]);
	const terminologyService = createMockTerminologyService();
	vi.mocked(terminologyService.getAllTerminology).mockResolvedValue(
		THE_TERMINOLOGY,
	);
	const rbacService = createMockRbacService();
	const services = createMockApiServiceContext({
		levelService,
		terminologyService,
		rbacService,
		portfolioService: createMockPortfolioService(),
		teamService: createMockTeamService(),
		licensingService: createMockLicensingService(),
		optionalFeatureService: createMockOptionalFeatureService(),
		updateSubscriptionService: createMockUpdateSubscriptionService(),
		featureService: aFeatureServiceAnswering(Promise.resolve(aList([]))),
	});
	return { services, rbacService };
};

type Services = ReturnType<typeof theServices>["services"];

const around =
	(services: Services) =>
	({ children }: Readonly<{ children: ReactNode }>) => (
		<ApiServiceContext.Provider value={services}>
			<TerminologyProvider>{children}</TerminologyProvider>
		</ApiServiceContext.Provider>
	);

const withQueries = (Around: ReturnType<typeof around>) => {
	const queries = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	return ({ children }: Readonly<{ children: ReactNode }>) => (
		<QueryClientProvider client={queries}>
			<Around>{children}</Around>
		</QueryClientProvider>
	);
};

const show = (services: Services, ui: ReactNode) => {
	const Around = around(services);
	renderWithQueryClient(<Around>{ui}</Around>);
};

interface PageVisit {
	levels?: LevelsAnswer;
	premium?: boolean;
	/** How many units the free limit of the page's level finds. */
	units?: number;
	/** Whether the server refuses to show the unit. */
	refused?: boolean;
}

const theServicesOfAPage = ({
	levels = "read",
	premium = false,
	units = 1,
	refused = false,
}: PageVisit) => {
	const { services } = theServices(levels);
	vi.mocked(services.licensingService.getLicenseStatus).mockResolvedValue({
		hasLicense: premium,
		isValid: premium,
		canUsePremiumFeatures: premium,
	});
	const unit = Object.assign(new Portfolio(), { id: 9, name: "Growth" });
	services.unitService.listUnits = vi
		.fn()
		.mockResolvedValue(
			Array.from({ length: units }, (_, index) =>
				Object.assign(new Portfolio(), { id: index + 1, name: `U${index}` }),
			),
		);
	services.unitService.getUnit = refused
		? vi.fn().mockRejectedValue(new ApiError(404, "Not found"))
		: vi.fn().mockResolvedValue(unit);
	services.unitService.getUnitSettings = vi
		.fn()
		.mockResolvedValue({ id: 9, name: "Growth", workItemTypes: [] });
	return services;
};

const visitAnUpperUnit = (level: number, visit: PageVisit = {}) => {
	const services = theServicesOfAPage(visit);
	show(
		services,
		<MemoryRouter initialEntries={[`/levels/${level}/units/9/features`]}>
			<Routes>
				<Route
					path="/levels/:level/units/:unit/:tab"
					element={<UpperUnitDetail />}
				/>
			</Routes>
		</MemoryRouter>,
	);
	return services;
};

const visitALeafUnit = (visit: PageVisit) => {
	const services = theServicesOfAPage(visit);
	const unit = Object.assign(new Team(), { id: 9, name: "Zenith" });
	services.unitService.getUnit = vi
		.fn()
		.mockResolvedValue(visit.refused ? null : unit);
	show(
		services,
		<MemoryRouter initialEntries={["/levels/1/units/9/features"]}>
			<Routes>
				<Route path="/levels/1/units/:unit/:tab" element={<LeafUnitDetail />} />
			</Routes>
		</MemoryRouter>,
	);
};

const hoverOver = async (button: HTMLElement) => {
	await userEvent.hover(button.parentElement as HTMLElement);
};

const expectTheTooltipToRead = async (text: string) => {
	await waitFor(() => {
		expect(screen.getByRole("tooltip").textContent).toBe(text);
	});
};

const PREMIUM_NEEDED = "This feature requires a premium license.";

const refreshButtonNamed = (name: string) =>
	screen.findByRole("button", { name });

beforeEach(() => {
	stubTheScreenSizeTheGridAsksFor();
	localStorage.clear();
});

describe("the activity list", () => {
	const aTask = (
		updateType: IUpdateTask["updateType"],
		level: number | null,
	): IUpdateTask & { level: number | null } => ({
		updateType,
		id: 4,
		name: "Alpha",
		status: "InProgress",
		level,
	});

	it.each([
		{
			task: aTask("Features", 3),
			levels: "read" as const,
			row: "Refreshing Strategy 'Alpha' — Running",
		},
		{
			task: aTask("Forecasts", 2),
			levels: "loading" as const,
			row: "Forecasting Programme 'Alpha' — Running",
		},
		{
			task: aTask("Features", 3),
			levels: "loading" as const,
			row: "Refreshing 'Alpha' — Running",
		},
		{
			task: aTask("PortfolioDelete", null),
			levels: "read" as const,
			row: "Removing 'Alpha' — Running",
		},
		{
			task: aTask("TeamDelete", null),
			levels: "read" as const,
			row: "Removing Crew 'Alpha' — Running",
		},
	])(
		"reads $row for a unit on level $task.level while the levels are $levels",
		async ({ task, levels, row }) => {
			show(
				theServices(levels).services,
				<ActivitySection
					tasks={[task]}
					stopAsked={new Set()}
					onCancel={vi.fn()}
				/>,
			);

			await waitFor(() => {
				expect(
					screen.getByTestId(`task-manager-row-${task.updateType}-4`)
						.textContent,
				).toBe(row);
			});
		},
	);
});

describe("a failure about the members of a unit", () => {
	const theMembersOfAUnit = (level: number, levels: LevelsAnswer) => {
		const { services, rbacService } = theServices(levels);
		vi.mocked(rbacService.getPortfolioMembers).mockRejectedValue(
			new Error("x"),
		);
		vi.mocked(rbacService.upsertPortfolioMember).mockRejectedValue(
			new Error("x"),
		);
		rbacService.removePortfolioMember = vi
			.fn()
			.mockRejectedValue(new Error("x"));
		const Around = around(services);
		const { result } = renderHook(
			() => useScopedAccess("Portfolio", 9, level),
			{ wrapper: withQueries(Around) },
		);
		return result;
	};

	const expectTheFailureOf = async (
		result: ReturnType<typeof theMembersOfAUnit>,
		ask: () => Promise<void>,
		message: string,
	) => {
		await waitFor(async () => {
			await act(ask);
			expect(result.current.membersError).toBe(message);
		});
	};

	it.each([
		{
			level: 3,
			levels: "read" as const,
			message: "Failed to load strategy members.",
		},
		{
			level: 3,
			levels: "loading" as const,
			message: "Failed to load members.",
		},
		{
			level: 2,
			levels: "loading" as const,
			message: "Failed to load programme members.",
		},
	])(
		"reads $message on level $level while the levels are $levels",
		async ({ level, levels, message }) => {
			const result = theMembersOfAUnit(level, levels);

			await expectTheFailureOf(
				result,
				() => result.current.loadMembers(),
				message,
			);
		},
	);

	it("names the unit's level when a role cannot be changed or a member removed", async () => {
		const result = theMembersOfAUnit(3, "read");

		await expectTheFailureOf(
			result,
			() => result.current.assignRole(1, "Viewer" as never),
			"Failed to update strategy member role.",
		);
		await expectTheFailureOf(
			result,
			() => result.current.removeMember(1),
			"Failed to remove strategy member.",
		);
	});
});

describe("Refresh for a free user", () => {
	it("is off on a unit above the second level, however few units there are", async () => {
		visitAnUpperUnit(3);
		const refresh = await refreshButtonNamed("Refresh Goals");

		await waitFor(() => expect(refresh).toBeDisabled());
	});

	it("says that such units cannot be updated", async () => {
		visitAnUpperUnit(3);

		await hoverOver(await refreshButtonNamed("Refresh Goals"));

		await expectTheTooltipToRead(
			`${PREMIUM_NEEDED} Free users cannot update strategies`,
		);
	});

	it("is off and names no level above the second while the levels are not read", async () => {
		visitAnUpperUnit(3, { levels: "loading" });
		const refresh = await refreshButtonNamed("Refresh items");

		await hoverOver(refresh);

		await expectTheTooltipToRead(
			`${PREMIUM_NEEDED} Free users cannot update at this level`,
		);
		expect(refresh).toBeDisabled();
	});

	it.each(["read", "loading"] as const)(
		"says how many units of the second level can be updated while the levels are %s",
		async (levels) => {
			visitAnUpperUnit(2, { levels, units: 2 });

			await hoverOver(await refreshButtonNamed("Refresh Epics"));

			await expectTheTooltipToRead(
				`${PREMIUM_NEEDED} Free users can only update up to 1 programme`,
			);
		},
	);

	it("says how many leaf units can be updated", async () => {
		visitALeafUnit({ units: 4 });

		await hoverOver(await refreshButtonNamed("Update Crew Data"));

		await expectTheTooltipToRead(
			`${PREMIUM_NEEDED} Free users can only update up to 3 crews`,
		);
	});

	it.each([
		{ who: "a free user with one unit", level: 2, premium: false },
		{ who: "a premium user", level: 3, premium: true },
	])("stays on for $who on level $level", async ({ level, premium }) => {
		const services = visitAnUpperUnit(level, { premium });
		const items = level === 3 ? "Goals" : "Epics";
		const refresh = await refreshButtonNamed(`Refresh ${items}`);
		await waitFor(() => {
			expect(services.licensingService.getLicenseStatus).toHaveBeenCalled();
			if (!premium) {
				expect(services.unitService.listUnits).toHaveBeenCalledWith(2);
			}
		});

		await hoverOver(refresh);

		await expectTheTooltipToRead(`Refresh ${items}`);
		expect(refresh).toBeEnabled();
	});
});

const UNAVAILABLE =
	"is unavailable or you no longer have access. Contact a System Admin if you need access restored.";

describe("a unit that is not available", () => {
	it.each([
		{ level: 3, levels: "read" as const, subject: "This Strategy" },
		{ level: 3, levels: "loading" as const, subject: "This page" },
		{ level: 2, levels: "loading" as const, subject: "This Programme" },
		// The address names no level above the leaf units, so there is no level to speak of.
		{ level: 1, levels: "read" as const, subject: "This page" },
	])(
		"is called $subject at an address on level $level while the levels are $levels",
		async ({ level, levels, subject }) => {
			visitAnUpperUnit(level, { levels, refused: true });

			await waitFor(() => {
				expect(screen.getByRole("alert").textContent).toBe(
					`${subject} ${UNAVAILABLE}`,
				);
			});
		},
	);

	it("is called by the leaf unit's word on a leaf unit's page", async () => {
		visitALeafUnit({ refused: true });

		await waitFor(() => {
			expect(screen.getByRole("alert").textContent).toBe(
				`This Crew ${UNAVAILABLE}`,
			);
		});
	});
});

describe("creating a unit above the second level while its words are not read", () => {
	const startCreating = (levels: LevelsAnswer) => {
		const services = theServicesOfAPage({ levels, premium: true });
		show(
			services,
			<MemoryRouter initialEntries={["/levels/3/units/new"]}>
				<Routes>
					<Route path="/levels/:level/units/new" element={<EditUpperUnit />} />
				</Routes>
			</MemoryRouter>,
		);
	};

	it("is headed without a unit word", async () => {
		startCreating("loading");

		await waitFor(() => {
			expect(screen.getByRole("heading", { level: 4 }).textContent).toBe(
				"Create",
			);
		});
	});

	// The wizard only spins while the levels load, so its text is read once they have failed.
	it("asks for a connection without a unit word", async () => {
		startCreating("failed");

		expect(
			(await screen.findByText(/^Select the connection/)).textContent,
		).toBe("Select the connection to use:");
	});
});

describe("the list of a unit with no items", () => {
	it.each([
		{ level: 3, sentence: "There are no items yet." },
		{ level: 2, sentence: "This Programme has no Epics yet." },
	])(
		"reads $sentence on level $level while the levels are not read",
		async ({ level, sentence }) => {
			visitAnUpperUnit(level, { levels: "loading", premium: true });

			expect(await screen.findByText(sentence)).toBeVisible();
		},
	);
});

describe("why an item cannot be moved", () => {
	const theItem = (level: number | undefined) =>
		({ id: 7, name: "Coral Reef", level, projects: [] }) as unknown as IFeature;

	const openTheMoveMenu = async (
		level: number | undefined,
		reason: "orphan" | "no-write",
		levels: LevelsAnswer,
	) => {
		const gate: FeatureMoveGate = {
			enabled: false,
			reason,
			blockingPortfolios: [],
		};
		show(
			theServices(levels).services,
			<FeatureMoveMenu
				feature={theItem(level)}
				gate={gate}
				onMove={vi.fn()}
				visibleNeighbours={{}}
			/>,
		);
		await userEvent.click(
			screen.getByRole("button", { name: "Move Coral Reef" }),
		);
	};

	const expectTheRefusal = async (sentence: string) => {
		await waitFor(() => {
			const menu = screen.getByRole("menu").parentElement as HTMLElement;
			expect(within(menu).getByText(/Coral Reef|This /).textContent).toBe(
				sentence,
			);
		});
	};

	const nobody = (unit: string) =>
		`Coral Reef belongs to no ${unit}, so nobody can decide where it sits.`;
	const somebodyElses = (subject: string, place: string) =>
		`This ${subject} is also worked on ${place} you do not run, so moving it would re-sequence somebody else's delivery.`;

	it.each([
		{
			level: 3,
			reason: "orphan" as const,
			levels: "read" as const,
			sentence: nobody("Strategy"),
		},
		// An item no unit holds has no level; it is taken for one of the second level.
		{
			level: undefined,
			reason: "orphan" as const,
			levels: "read" as const,
			sentence: nobody("Programme"),
		},
		{
			level: 3,
			reason: "no-write" as const,
			levels: "read" as const,
			sentence: somebodyElses("Goal", "in a Strategy"),
		},
		{
			level: 2,
			reason: "no-write" as const,
			levels: "loading" as const,
			sentence: somebodyElses("Epic", "in a Programme"),
		},
		{
			level: 3,
			reason: "no-write" as const,
			levels: "loading" as const,
			sentence: somebodyElses("item", "somewhere"),
		},
	])(
		"reads $sentence for an item of level $level while the levels are $levels",
		async ({ level, reason, levels, sentence }) => {
			await openTheMoveMenu(level, reason, levels);

			await expectTheRefusal(sentence);
		},
	);
});
