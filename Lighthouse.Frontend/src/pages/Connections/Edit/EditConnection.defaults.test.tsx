import { createTheme, ThemeProvider } from "@mui/material";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import {
	type IConnectionDefaults,
	type IEstimationDefault,
	type IWorkTrackingSystemConnection,
	WorkTrackingSystemConnection,
	type WorkTrackingSystemType,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { WorkTrackingSystemService } from "../../../services/Api/WorkTrackingSystemService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockTerminologyService,
	createMockWorkTrackingSystemService,
} from "../../../tests/MockApiServiceProvider";
import EditConnectionPage from "./EditConnection";

/**
 * Priya, System Admin of the Payments department, opens "Jira DC – Payments" and sets, once, the field
 * every Team and Portfolio on it reads unless it names its own. The connection page gains a section
 * "Defaults for Teams and Portfolios" below the Additional Fields, with one row per setting the tracker
 * honours. Before a save that changes a default somebody follows, the page says how many follow it, never
 * who; the names go to the log. Nobody following means no question at all.
 *
 * The page is real down to its editors; only the server, the router and the usage data reporter are
 * stand-ins.
 */

const { mockNavigate, reportUsage, route } = vi.hoisted(() => ({
	mockNavigate: vi.fn(),
	reportUsage: vi.fn(),
	route: { id: "7" as string | undefined },
}));

vi.mock("react-router", async () => {
	const actual = await vi.importActual("react-router");
	return {
		...actual,
		useNavigate: () => mockNavigate,
		useParams: () => ({ id: route.id }),
	};
});

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
		canCreatePortfolio: true,
		canCreateTeam: true,
		createPortfolioTooltip: "",
		createTeamTooltip: "",
	}),
}));

vi.mock(
	"../../../services/UsageData/usageDataReporter",
	async (importOriginal) => ({
		...(await importOriginal<
			typeof import("../../../services/UsageData/usageDataReporter")
		>()),
		useUsageDataReporter: () => reportUsage,
	}),
);

const JiraDcPayments = "Jira DC – Payments";
const JiraDcTreasury = "Jira DC – Treasury";
const CausedBy = "Caused by";
const ParentLink = "Parent Link";
const StoryPoints = "Story Points";

const TheFieldsQuestion = "Update 4 Teams and 2 Portfolios?";

type Words = {
	team: string;
	teams: string;
	portfolio: string;
	portfolios: string;
	feature: string;
	features: string;
};

const TheDefaultWords: Words = {
	team: "Team",
	teams: "Teams",
	portfolio: "Portfolio",
	portfolios: "Portfolios",
	feature: "Feature",
	features: "Features",
};

type Followers = Partial<Record<DefaultMember, number>>;

type DefaultMember =
	| "parentOverrideForTeams"
	| "estimationForTeams"
	| "parentOverrideForPortfolios"
	| "dependencyFieldForPortfolios"
	| "sizeEstimateFieldForPortfolios"
	| "featureOwnerFieldForPortfolios"
	| "estimationForPortfolios";

const EveryDefault: DefaultMember[] = [
	"parentOverrideForTeams",
	"estimationForTeams",
	"parentOverrideForPortfolios",
	"dependencyFieldForPortfolios",
	"sizeEstimateFieldForPortfolios",
	"featureOwnerFieldForPortfolios",
	"estimationForPortfolios",
];

const WhatEachTrackerOffers: Record<WorkTrackingSystemType, DefaultMember[]> = {
	Jira: EveryDefault,
	AzureDevOps: EveryDefault,
	Csv: [
		"estimationForTeams",
		"featureOwnerFieldForPortfolios",
		"estimationForPortfolios",
	],
	Linear: [],
	ServiceNow: [],
};

const TheFields = [
	{ id: 11, displayName: CausedBy, reference: "customfield_10500" },
	{ id: 12, displayName: ParentLink, reference: "customfield_10014" },
	{ id: 13, displayName: StoryPoints, reference: "customfield_10016" },
];

const sourcesOf = (...fieldIds: number[]) =>
	fieldIds.map((additionalFieldDefinitionId) => ({
		kind: "AdditionalField" as const,
		additionalFieldDefinitionId,
	}));

const StoryPointsInPoints: IEstimationDefault = {
	additionalFieldDefinitionId: 13,
	unit: "Points",
	useNonNumericEstimation: false,
	estimationCategoryValues: [],
};

const NoAnimations = createTheme({
	transitions: { duration: { enteringScreen: 0, leavingScreen: 0 } },
});

const jiraDcPayments = ({
	id = 7,
	name = JiraDcPayments,
	tracker = "Jira" as WorkTrackingSystemType,
	followers = { parentOverrideForTeams: 3 } as Followers,
	followerGroups = undefined as
		| { follows: DefaultMember[]; count: number }[]
		| undefined,
	defaults = {} as IConnectionDefaults,
} = {}) =>
	Object.assign(
		new WorkTrackingSystemConnection({
			id,
			name,
			workTrackingSystem: tracker,
			authenticationMethodKey: "jira.datacenter",
			availableAuthenticationMethods: [
				{
					key: "jira.datacenter",
					displayName: "Jira Data Center",
					options: [],
				},
			],
			options: [
				{
					key: "Url",
					value: "https://jira.payments.example",
					isSecret: false,
					isOptional: false,
				},
			],
			additionalFieldDefinitions: TheFields,
		}),
		{
			usedBy: { teams: 4, portfolios: 2, followers, followerGroups },
			defaults,
			supportedDefaults: WhatEachTrackerOffers[tracker],
		},
	);

// Each read of the connections answers with the next of these; the last one answers every later read.
type Answers = Promise<IWorkTrackingSystemConnection[]>[];

const givenPriyaOpensJiraDcPayments = async ({
	connection = jiraDcPayments(),
	words = TheDefaultWords,
	loading = undefined as Promise<IWorkTrackingSystemConnection[]> | undefined,
	answers = undefined as Answers | undefined,
}: {
	connection?: IWorkTrackingSystemConnection;
	words?: Words;
	loading?: Promise<IWorkTrackingSystemConnection[]>;
	answers?: Answers;
} = {}) => {
	const server = createMockWorkTrackingSystemService();
	const queued = [...(answers ?? [loading ?? Promise.resolve([connection])])];
	vi.mocked(server.getWorkTrackingSystems).mockResolvedValue([connection]);
	vi.mocked(server.getConfiguredWorkTrackingSystems).mockImplementation(() =>
		queued.length > 1 ? (queued.shift() as Answers[number]) : queued[0],
	);
	vi.mocked(server.validateWorkTrackingSystemConnection).mockResolvedValue({
		isValid: true,
	});
	vi.mocked(server.updateWorkTrackingSystemConnection).mockImplementation(
		async (saved) => saved,
	);

	const terminology = createMockTerminologyService();
	vi.mocked(terminology.getAllTerminology).mockResolvedValue(
		Object.entries(words).map(([key, value], index) => ({
			id: index + 1,
			key,
			defaultValue: TheDefaultWords[key as keyof Words],
			description: "",
			value,
		})),
	);

	const thePage = (
		<QueryClientProvider
			client={
				new QueryClient({
					defaultOptions: {
						queries: { retry: false },
						mutations: { retry: false },
					},
				})
			}
		>
			<ThemeProvider theme={NoAnimations}>
				<MemoryRouter>
					<ApiServiceContext.Provider
						value={createMockApiServiceContext({
							workTrackingSystemService: server,
							terminologyService: terminology,
						})}
					>
						<TerminologyProvider>
							<EditConnectionPage />
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>
	);
	render(thePage);

	if (loading === undefined && answers === undefined) {
		await screen.findByDisplayValue(JiraDcPayments);
	}

	if (words.team !== TheDefaultWords.team) {
		await waitFor(() =>
			expect(terminology.getAllTerminology).toHaveBeenCalled(),
		);
	}

	return server;
};

// --- Where things are on the page ---

const theQuestion = (title: string) =>
	screen.findByRole("dialog", { name: title });

// --- What Priya does ---

const whenPriyaPressesSave = () =>
	fireEvent.click(screen.getByRole("button", { name: /^Save$/ }));

const whenSheAnswers = async (title: string, answer: string) => {
	const question = await theQuestion(title);
	fireEvent.click(within(question).getByRole("button", { name: answer }));
};

// --- What she sees, and what is sent ---

const theSave = (
	server: ReturnType<typeof createMockWorkTrackingSystemService>,
) => {
	const [saved, choice] = vi.mocked(server.updateWorkTrackingSystemConnection)
		.mock.calls[0];
	return {
		defaults: (saved as unknown as { defaults?: Record<string, unknown> })
			.defaults,
		choice,
	};
};

const theSaveIsSent = (
	server: ReturnType<typeof createMockWorkTrackingSystemService>,
) =>
	waitFor(() =>
		expect(server.updateWorkTrackingSystemConnection).toHaveBeenCalledTimes(1),
	);

describe("defaults set once on the connection", () => {
	beforeEach(() => {
		vi.clearAllMocks();
		route.id = "7";
	});

	describe("a save on the connection page, where the defaults are no longer edited", () => {
		it("a save that changes neither a default nor a field sends the defaults as they were and asks nothing", async () => {
			const server = await givenPriyaOpensJiraDcPayments({
				connection: jiraDcPayments({
					defaults: {
						parentOverrideForTeams: 11,
						parentSourcesForTeams: sourcesOf(11),
					},
				}),
			});

			whenPriyaPressesSave();

			await theSaveIsSent(server);
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
			expect(theSave(server).defaults).toEqual({
				parentSourcesForTeams: sourcesOf(11),
			});
		});

		it("removing the field an Estimation default names leaves every default as it stands, so the refusal can name it", async () => {
			const server = await givenPriyaOpensJiraDcPayments({
				connection: jiraDcPayments({
					defaults: {
						parentSourcesForTeams: sourcesOf(11),
						estimationForTeams: StoryPointsInPoints,
					},
				}),
			});

			const storyPoints = screen
				.getByText(StoryPoints, { selector: ".MuiListItemText-primary" })
				.closest("li") as HTMLElement;
			fireEvent.click(
				within(storyPoints).getByRole("button", { name: "delete" }),
			);
			whenPriyaPressesSave();
			const question = await screen.findByRole("dialog");
			fireEvent.click(
				within(question).getByRole("button", { name: "Save only" }),
			);

			await theSaveIsSent(server);
			expect(theSave(server).defaults).toEqual({
				parentSourcesForTeams: sourcesOf(11),
				estimationForTeams: StoryPointsInPoints,
			});
		});

		it("removing a field a Parent sources list names leaves the list as it stands, so the refusal names the default", async () => {
			const server = await givenPriyaOpensJiraDcPayments({
				connection: jiraDcPayments({
					defaults: { parentSourcesForTeams: sourcesOf(11, 12) },
				}),
			});
			const refusal =
				'"Caused by" cannot be removed. It is the Teams\' Parent sources default. Nothing was saved.';
			vi.mocked(server.updateWorkTrackingSystemConnection).mockRejectedValue(
				new ApiError(
					409,
					refusal,
					undefined,
					undefined,
					"additional-field-in-use",
				),
			);

			const causedBy = screen
				.getByText(CausedBy, { selector: ".MuiListItemText-primary" })
				.closest("li") as HTMLElement;
			fireEvent.click(within(causedBy).getByRole("button", { name: "delete" }));

			whenPriyaPressesSave();
			await whenSheAnswers(TheFieldsQuestion, "Save only");

			await theSaveIsSent(server);
			expect(theSave(server).defaults).toEqual({
				parentSourcesForTeams: sourcesOf(11, 12),
			});
			expect(await screen.findByText(refusal)).toBeInTheDocument();
		});

		it("renaming the connection sends the Portfolios' default it was loaded with", async () => {
			const asTheServerSendsIt = JSON.parse(
				JSON.stringify(
					jiraDcPayments({
						defaults: { parentSourcesForPortfolios: sourcesOf(12) },
					}),
				),
			);
			const realService = new WorkTrackingSystemService();
			const put = vi.fn(async (_path: string, body: unknown) => ({
				data: body,
			}));
			Object.assign(realService, {
				apiService: {
					get: async () => ({ data: [asTheServerSendsIt] }),
					put,
				},
			});
			const server = await givenPriyaOpensJiraDcPayments({
				answers: [realService.getConfiguredWorkTrackingSystems()],
			});
			vi.mocked(server.updateWorkTrackingSystemConnection).mockImplementation(
				(saved, choice) =>
					realService.updateWorkTrackingSystemConnection(saved, choice),
			);
			const theName = await screen.findByDisplayValue(JiraDcPayments);

			fireEvent.change(theName, { target: { value: JiraDcTreasury } });
			whenPriyaPressesSave();

			await waitFor(() => expect(put).toHaveBeenCalledTimes(1));
			const [, body] = put.mock.calls[0];
			expect((body as { defaults?: unknown }).defaults).toEqual({
				parentSourcesForPortfolios: sourcesOf(12),
			});
		});
	});
});
