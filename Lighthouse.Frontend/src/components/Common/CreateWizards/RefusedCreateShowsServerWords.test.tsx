import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	act,
	fireEvent,
	render,
	renderHook,
	screen,
	waitFor,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { getWizardsForSystem } from "../../../components/DataRetrievalWizards";
import { useCreateWizard } from "../../../hooks/useCreateWizard";
import type { IBoardInformation } from "../../../models/Boards/BoardInformation";
import type { DataRetrievalWizardProps } from "../../../models/DataRetrievalWizard/DataRetrievalWizard";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import type { ITeamSettings } from "../../../models/Team/TeamSettings";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import EditUpperUnitPage from "../../../pages/Portfolios/Edit/EditUpperUnit";
import EditTeamPage from "../../../pages/Teams/Edit/EditTeam";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { PortfolioService } from "../../../services/Api/PortfolioService";
import { TeamService } from "../../../services/Api/TeamService";
import { UnitService } from "../../../services/Api/UnitService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { pastTheAutosaveDelay } from "../../../tests/pastTheAutosaveDelay";
import {
	createMockProjectSettings,
	createMockTeamSettings,
} from "../../../tests/TestDataProvider";
import ModifyTeamSettings from "../Team/ModifyTeamSettings";
import CreateLeafUnitWizard from "./CreateLeafUnitWizard";

const mockedAxios = vi.hoisted(() => {
	const client = {
		get: vi.fn(),
		post: vi.fn(),
		put: vi.fn(),
		delete: vi.fn(),
		patch: vi.fn(),
		interceptors: { response: { use: vi.fn() } },
		defaults: {},
	};
	return {
		client,
		isAxiosError: vi.fn(() => true),
		create: vi.fn(() => client),
	};
});

vi.mock("axios", () => ({ default: mockedAxios }));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		status: "ready",
		canCreateTeam: true,
		canUpdateTeamData: true,
		canCreatePortfolio: true,
		canUpdatePortfolioData: true,
	}),
}));

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));

vi.mock("../../../hooks/useUnitLists", () => ({
	useUnitListsChanged: () => vi.fn().mockResolvedValue(undefined),
	useTeamsLoader: () => async () => [],
}));

vi.mock("../../DataRetrievalWizards", () => ({
	getWizardsForSystem: vi.fn().mockReturnValue([]),
}));

const boardInfo: IBoardInformation = {
	dataRetrievalValue: "SELECT * FROM WorkItems",
	workItemTypes: ["User Story"],
	toDoStates: ["New"],
	doingStates: ["Active"],
	doneStates: ["Closed"],
};

const aRefusalWithBody = (body: unknown) => ({
	isAxiosError: true,
	message: "Request failed with status code 400",
	response: { status: 400, data: body },
});

const FIRST_ENTRY = "Doing state 'Active' is also a to do state";
const SECOND_ENTRY = "The query must not be empty";
const PLAIN_WORDS = "A Team named 'Platform Crew' already exists.";
const PORTFOLIO_WORDS =
	"A Portfolio named 'Platform Programme' already exists.";
const LEVEL_NOT_FILLED_WORDS =
	"My Jira is a Linear connection, which fills the levels up to the Initiative level only, so it cannot hold a Program.";
const DETAIL_WORDS = "The throughput history must be at least 1 day.";

const aConnection = (id: number, name: string) =>
	new WorkTrackingSystemConnection({
		id,
		name,
		workTrackingSystem: "Jira",
		options: [],
		additionalFieldDefinitions: [],
		defaults: {},
		supportedDefaults: [],
	});

const refusedCreateWith = (body: unknown) => {
	mockedAxios.client.post.mockRejectedValueOnce(aRefusalWithBody(body));
};

const aRetryThatNeverAnswers = () => {
	mockedAxios.client.post.mockReturnValueOnce(new Promise(() => undefined));
};

const boxText = (words: string) =>
	screen.getByText(new RegExp(words.slice(0, 20))).textContent;

describe("A refused create of a leaf unit", () => {
	let teamService: TeamService;

	beforeEach(() => {
		teamService = new TeamService();
		vi.mocked(getWizardsForSystem).mockReturnValue([]);
	});

	afterEach(() => {
		mockedAxios.client.post.mockReset();
		mockedAxios.client.put.mockReset();
		vi.useRealTimers();
	});

	describe("in the words the server sent", () => {
		it.each([
			["a plain sentence", PLAIN_WORDS, PLAIN_WORDS],
			[
				"a list of sentences, one per line",
				[FIRST_ENTRY, SECOND_ENTRY],
				`${FIRST_ENTRY}\n${SECOND_ENTRY}`,
			],
			[
				"a problem description with a detail",
				{ title: "Bad Request", status: 400, detail: DETAIL_WORDS },
				DETAIL_WORDS,
			],
			["an object with a message", { message: PLAIN_WORDS }, PLAIN_WORDS],
			[
				"an empty list, which says nothing",
				[],
				"Request failed with status code 400",
			],
		])("reaches the caller from %s", async (_shape, body, words) => {
			refusedCreateWith(body);

			const refusal = await teamService
				.createTeam(createMockTeamSettings())
				.catch((error: unknown) => error);

			expect(refusal).toBeInstanceOf(ApiError);
			expect((refusal as ApiError).message).toBe(words);
		});
	});

	describe("in the create wizard", () => {
		const renderWizardAtNameAndCreate = async () => {
			const user = userEvent.setup();
			const completeWizard = ({ onComplete }: DataRetrievalWizardProps) => (
				<button type="button" onClick={() => onComplete(boardInfo)}>
					Complete Wizard
				</button>
			);
			vi.mocked(getWizardsForSystem).mockReturnValue([
				{
					id: "mock.board",
					name: "Select Board",
					applicableSystemTypes: ["Jira"],
					applicableSettingsContexts: ["team"],
					component: completeWizard,
				},
			]);
			const context = createMockApiServiceContext({
				connectionMappingService: {
					getMapping: vi.fn().mockResolvedValue({
						connectionId: 1,
						usesItemTypes: true,
						version: "v1",
						levels: [
							{
								level: 1,
								unitCount: 0,
								types: [{ name: "User Story", onBothLevels: false }],
							},
						],
					}),
				},
			});
			render(
				<QueryClientProvider client={new QueryClient()}>
					<MemoryRouter>
						<ApiServiceContext.Provider value={context}>
							<TerminologyProvider>
								<CreateLeafUnitWizard
									getConnections={vi
										.fn()
										.mockResolvedValue([aConnection(1, "My Jira")])}
									validateUnitSettings={vi.fn().mockResolvedValue(true)}
									saveUnitSettings={async (settings: ITeamSettings) => {
										await teamService.createTeam(settings);
									}}
									onCancel={vi.fn()}
								/>
							</TerminologyProvider>
						</ApiServiceContext.Provider>
					</MemoryRouter>
				</QueryClientProvider>,
			);
			await user.click(await screen.findByRole("button", { name: /My Jira/ }));
			await user.click(
				await screen.findByRole("button", { name: /Select Board/ }),
			);
			await user.click(await screen.findByText("Complete Wizard"));
			const nameInput = await screen.findByLabelText("Team Name");
			await user.clear(nameInput);
			await user.type(nameInput, "Platform Crew");
			return user;
		};

		it("shows the sentence in the error box, keeps the name and clears the box on the next try", async () => {
			const user = await renderWizardAtNameAndCreate();
			refusedCreateWith(PLAIN_WORDS);

			await user.click(screen.getByRole("button", { name: /Create/ }));

			expect(await screen.findByText(PLAIN_WORDS)).toBeInTheDocument();
			expect(screen.getByLabelText("Team Name")).toHaveValue("Platform Crew");

			await waitFor(() =>
				expect(screen.getByRole("button", { name: /Create/ })).toBeEnabled(),
			);
			aRetryThatNeverAnswers();
			await user.click(screen.getByRole("button", { name: /Create/ }));

			await waitFor(() =>
				expect(screen.queryByText(PLAIN_WORDS)).not.toBeInTheDocument(),
			);
			expect(screen.getByLabelText("Team Name")).toHaveValue("Platform Crew");
		});

		it("shows each entry of a list on its own line", async () => {
			const user = await renderWizardAtNameAndCreate();
			refusedCreateWith([FIRST_ENTRY, SECOND_ENTRY]);

			await user.click(screen.getByRole("button", { name: /Create/ }));

			await screen.findByText(new RegExp(FIRST_ENTRY));
			expect(boxText(FIRST_ENTRY)).toBe(`${FIRST_ENTRY}\n${SECOND_ENTRY}`);
		});

		it("shows the detail of a problem description", async () => {
			const user = await renderWizardAtNameAndCreate();
			refusedCreateWith({
				title: "Bad Request",
				status: 400,
				detail: DETAIL_WORDS,
			});

			await user.click(screen.getByRole("button", { name: /Create/ }));

			expect(await screen.findByText(DETAIL_WORDS)).toBeInTheDocument();
		});

		it("shows the words of a connection that cannot fill the level", async () => {
			const user = await renderWizardAtNameAndCreate();
			mockedAxios.client.post.mockRejectedValueOnce({
				isAxiosError: true,
				message: "Request failed with status code 409",
				response: {
					status: 409,
					data: {
						title: "Level not filled by the connection",
						status: 409,
						code: "level-not-filled-by-connection",
						detail: LEVEL_NOT_FILLED_WORDS,
					},
				},
			});

			await user.click(screen.getByRole("button", { name: /Create/ }));

			expect(
				await screen.findByText(LEVEL_NOT_FILLED_WORDS),
			).toBeInTheDocument();
		});
	});

	describe("in the create form", () => {
		const aForm = (props: { isNew?: boolean } = {}) => (
			<QueryClientProvider client={new QueryClient()}>
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({
						teamService: {
							getForecastFilterSchema: vi.fn().mockResolvedValue(null),
						} as unknown as TeamService,
					})}
				>
					<ModifyTeamSettings
						title="Create Team"
						getWorkTrackingSystems={async () => [
							aConnection(7, "Summary Jira"),
							aConnection(8, "Other Jira"),
						]}
						getTeamSettings={async () => ({
							...createMockTeamSettings(),
							id: 0,
							name: "Platform Crew",
							workTrackingSystemConnectionId: 7,
						})}
						validateTeamSettings={vi.fn().mockResolvedValue(true)}
						saveTeamSettings={(settings: ITeamSettings) =>
							teamService.createTeam(settings)
						}
						{...props}
					/>
				</ApiServiceContext.Provider>
			</QueryClientProvider>
		);

		const typeANameAndSave = async (name: string) => {
			const nameInput = await screen.findByLabelText("Name");
			fireEvent.change(nameInput, { target: { value: name } });
			await pastTheAutosaveDelay();
		};

		it("shows the detail of a refused new leaf unit, keeps the fields and clears the box when an input changes", async () => {
			vi.useFakeTimers({ shouldAdvanceTime: true });
			refusedCreateWith({
				title: "Bad Request",
				status: 400,
				detail: DETAIL_WORDS,
			});
			render(aForm({ isNew: true }));

			await typeANameAndSave("Platform Crew 2");

			expect(await screen.findByText(DETAIL_WORDS)).toBeInTheDocument();
			expect(screen.getByLabelText("Name")).toHaveValue("Platform Crew 2");

			fireEvent.change(screen.getByLabelText("Name"), {
				target: { value: "Platform Crew 3" },
			});

			expect(screen.queryByText(DETAIL_WORDS)).not.toBeInTheDocument();
		});

		it("clears the words of a refused save when the next save starts", async () => {
			vi.useFakeTimers({ shouldAdvanceTime: true });
			refusedCreateWith([FIRST_ENTRY, SECOND_ENTRY]);
			render(aForm({ isNew: true }));
			await typeANameAndSave("Platform Crew 2");
			await screen.findByText(new RegExp(FIRST_ENTRY));
			expect(boxText(FIRST_ENTRY)).toBe(`${FIRST_ENTRY}\n${SECOND_ENTRY}`);

			aRetryThatNeverAnswers();
			fireEvent.click(await screen.findByRole("button", { name: /Retry/ }));

			await waitFor(() =>
				expect(screen.queryByText(new RegExp(FIRST_ENTRY))).toBeNull(),
			);
		});

		it("shows no new words when an existing leaf unit is refused on an edit", async () => {
			vi.useFakeTimers({ shouldAdvanceTime: true });
			mockedAxios.client.put.mockRejectedValueOnce(
				aRefusalWithBody(PLAIN_WORDS),
			);
			render(
				<QueryClientProvider client={new QueryClient()}>
					<ApiServiceContext.Provider
						value={createMockApiServiceContext({
							teamService: {
								getForecastFilterSchema: vi.fn().mockResolvedValue(null),
							} as unknown as TeamService,
						})}
					>
						<ModifyTeamSettings
							title="Update Team"
							getWorkTrackingSystems={async () => [
								aConnection(7, "Summary Jira"),
								aConnection(8, "Other Jira"),
							]}
							getTeamSettings={async () => ({
								...createMockTeamSettings(),
								id: 3,
								workTrackingSystemConnectionId: 7,
							})}
							validateTeamSettings={vi.fn().mockResolvedValue(true)}
							saveTeamSettings={(settings: ITeamSettings) =>
								new UnitService().saveUnit(TEAM_LEVEL, settings)
							}
						/>
					</ApiServiceContext.Provider>
				</QueryClientProvider>,
			);

			await typeANameAndSave("Renamed Crew");
			await waitFor(() => expect(mockedAxios.client.put).toHaveBeenCalled());
			await screen.findByRole("button", { name: /Retry/ });

			expect(screen.queryByText(PLAIN_WORDS)).not.toBeInTheDocument();
		});

		it("shows the words of a refused clone", async () => {
			vi.useFakeTimers({ shouldAdvanceTime: true });
			globalThis.history.pushState({}, "", "/teams/new?cloneFrom=3");
			refusedCreateWith(PLAIN_WORDS);
			const context = createMockApiServiceContext({
				teamService: Object.assign(teamService, {
					getTeamSettings: vi.fn().mockResolvedValue({
						...createMockTeamSettings(),
						id: 3,
						name: "Platform Crew",
						workTrackingSystemConnectionId: 7,
					}),
					getForecastFilterSchema: vi.fn().mockResolvedValue(null),
				}),
				workTrackingSystemService: {
					getConfiguredWorkTrackingSystems: vi
						.fn()
						.mockResolvedValue([
							aConnection(7, "Summary Jira"),
							aConnection(8, "Other Jira"),
						]),
				} as never,
			});
			render(
				<QueryClientProvider client={new QueryClient()}>
					<MemoryRouter initialEntries={["/teams/new?cloneFrom=3"]}>
						<ApiServiceContext.Provider value={context}>
							<Routes>
								<Route path="/teams/new" element={<EditTeamPage />} />
							</Routes>
						</ApiServiceContext.Provider>
					</MemoryRouter>
				</QueryClientProvider>,
			);

			await typeANameAndSave("Platform Crew Clone");

			expect(await screen.findByText(PLAIN_WORDS)).toBeInTheDocument();
			expect(screen.getByLabelText("Name")).toHaveValue("Platform Crew Clone");
			globalThis.history.pushState({}, "", "/");
		});
	});

	describe("when something other than the server refused", () => {
		it("is not turned into words and reaches the caller", async () => {
			const saveSettings = vi.fn().mockRejectedValue(new Error("offline"));
			const { result } = renderHook(() =>
				useCreateWizard({
					level: TEAM_LEVEL,
					defaultName: "New Team",
					getConnections: vi.fn().mockResolvedValue([]),
					getSchema: vi.fn().mockReturnValue(null),
					buildDto: (base, name) => ({ ...base, name }),
					validateSettings: vi.fn().mockResolvedValue(true),
					saveSettings,
					mappedTypesOn: vi.fn().mockResolvedValue([]),
				}),
			);
			await waitFor(() => expect(result.current.loading).toBe(false));

			await expect(act(() => result.current.handleCreate())).rejects.toThrow(
				"offline",
			);

			expect(result.current.validationError).toBeNull();
		});
	});
});

describe("A refused create of an upper unit", () => {
	beforeEach(() => {
		vi.mocked(getWizardsForSystem).mockReturnValue([]);
	});

	afterEach(() => {
		mockedAxios.client.post.mockReset();
		mockedAxios.client.put.mockReset();
		vi.useRealTimers();
		globalThis.history.pushState({}, "", "/");
	});

	const aPortfolioPage = (path: string, route: string, extra: object = {}) => {
		const portfolioService = Object.assign(new PortfolioService(), {
			getPortfolioSettings: vi.fn().mockResolvedValue({
				...createMockProjectSettings(),
				id: 3,
				name: "Platform Programme",
				workTrackingSystemConnectionId: 7,
			}),
			...extra,
		});
		const context = createMockApiServiceContext({
			portfolioService,
			workTrackingSystemService: {
				getConfiguredWorkTrackingSystems: vi
					.fn()
					.mockResolvedValue([
						aConnection(7, "Summary Jira"),
						aConnection(8, "Other Jira"),
					]),
			} as never,
			connectionMappingService: {
				getMapping: vi.fn().mockResolvedValue({
					connectionId: 7,
					usesItemTypes: true,
					version: "v1",
					levels: [
						{
							level: 2,
							unitCount: 0,
							types: [{ name: "User Story", onBothLevels: false }],
						},
					],
				}),
			},
		});
		const unitService = new UnitService();
		context.unitService.saveUnit = unitService.saveUnit.bind(unitService);
		context.unitService.validateUnit =
			unitService.validateUnit.bind(unitService);
		globalThis.history.pushState({}, "", path);
		render(
			<QueryClientProvider client={new QueryClient()}>
				<MemoryRouter initialEntries={[path]}>
					<ApiServiceContext.Provider value={context}>
						<TerminologyProvider>
							<Routes>
								<Route path={route} element={<EditUpperUnitPage />} />
							</Routes>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</QueryClientProvider>,
		);
	};

	const nameAndSave = async (name: string) => {
		fireEvent.change(await screen.findByLabelText("Name"), {
			target: { value: name },
		});
		await pastTheAutosaveDelay();
	};

	it("shows the sentence in the create wizard and keeps the name", async () => {
		const user = userEvent.setup();
		vi.mocked(getWizardsForSystem).mockReturnValue([
			{
				id: "mock.board",
				name: "Select Board",
				applicableSystemTypes: ["Jira"],
				applicableSettingsContexts: ["portfolio"],
				component: ({ onComplete }: DataRetrievalWizardProps) => (
					<button type="button" onClick={() => onComplete(boardInfo)}>
						Complete Wizard
					</button>
				),
			},
		]);
		mockedAxios.client.post.mockImplementation((url: string) =>
			url === "/levels/2/units/validate"
				? Promise.resolve({ data: true })
				: Promise.reject(aRefusalWithBody(PORTFOLIO_WORDS)),
		);
		aPortfolioPage("/levels/2/units/new", "/levels/:level/units/new");
		await user.click(
			await screen.findByRole("button", { name: /Summary Jira/ }),
		);
		await user.click(
			await screen.findByRole("button", { name: /Select Board/ }),
		);
		await user.click(await screen.findByText("Complete Wizard"));
		const nameInput = await screen.findByLabelText("Portfolio Name");
		await user.clear(nameInput);
		await user.type(nameInput, "Platform Programme");

		await user.click(screen.getByRole("button", { name: /Create/ }));

		expect(await screen.findByText(PORTFOLIO_WORDS)).toBeInTheDocument();
		expect(screen.getByLabelText("Portfolio Name")).toHaveValue(
			"Platform Programme",
		);
	});

	it("shows the sentence in the form of a refused clone and keeps the name", async () => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		refusedCreateWith(PORTFOLIO_WORDS);
		aPortfolioPage(
			"/levels/2/units/new?cloneFrom=3",
			"/levels/:level/units/new",
		);

		await nameAndSave("Platform Programme Clone");
		await waitFor(() => expect(mockedAxios.client.post).toHaveBeenCalled());

		expect(await screen.findByText(PORTFOLIO_WORDS)).toBeInTheDocument();
		expect(screen.getByLabelText("Name")).toHaveValue(
			"Platform Programme Clone",
		);
	});

	it("shows no new words when an existing upper unit is refused on an edit", async () => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		mockedAxios.client.put.mockRejectedValueOnce(
			aRefusalWithBody(PORTFOLIO_WORDS),
		);
		aPortfolioPage("/levels/2/units/3", "/levels/:level/units/:id");

		await nameAndSave("Renamed Programme");
		await waitFor(() => expect(mockedAxios.client.put).toHaveBeenCalled());
		await screen.findByRole("button", { name: /Retry/ });

		expect(screen.queryByText(PORTFOLIO_WORDS)).not.toBeInTheDocument();
	});
});
