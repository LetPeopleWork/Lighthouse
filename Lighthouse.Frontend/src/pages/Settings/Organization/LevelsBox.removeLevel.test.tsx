import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import Header from "../../../components/App/Header/Header";
import { pageFreshQueryKey } from "../../../hooks/pageFreshQueryKey";
import type { ILevel } from "../../../models/Levels/Level";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ILevelService } from "../../../services/Api/LevelService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockLicensingService,
	createMockRbacService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import LevelsBox from "./LevelsBox";

const { reportUsage } = vi.hoisted(() => ({ reportUsage: vi.fn() }));
vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => reportUsage,
}));

vi.mock("../../../hooks/useUpdateAll", () => ({
	useUpdateAll: () => ({
		handleUpdateAll: vi.fn(),
		globalUpdateStatus: { hasActiveUpdates: false, activeCount: 0 },
		isLoading: false,
		hasError: false,
	}),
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

const levelOne: ILevel = {
	level: 1,
	ordinal: 1,
	unitSingular: "Team",
	unitPlural: "Teams",
	itemSingular: "Work Item",
	itemPlural: "Work Items",
	unitCount: 3,
};

const levelTwoHolding = (unitCount: number): ILevel => ({
	level: 2,
	ordinal: 2,
	unitSingular: "Portfolio",
	unitPlural: "Portfolios",
	itemSingular: "Feature",
	itemPlural: "Features",
	unitCount,
});

const neverAnswered = () => new Promise<never>(() => {});

type Levels = () => Promise<ILevel[]>;

const aLevelServiceAnswering = (levels: Levels) => {
	const levelService = createMockLevelService();
	levelService.getLevels = vi.fn(levels);
	levelService.removeLevelAbove = vi.fn().mockResolvedValue(undefined);
	levelService.addLevelAbove = vi.fn().mockResolvedValue(undefined);
	return levelService;
};

/** The Levels box as a System Admin (or a viewer) on the free tier sees it. */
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
		.mockResolvedValue({ canUsePremiumFeatures: false }) as never;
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

const rowOf = (unitWords: string) => {
	const row = screen.getByText(unitWords).closest("tr");
	if (!row) {
		throw new Error(`${unitWords} is not shown as a row of the Levels box.`);
	}
	return row;
};

const removeOnLevelTwo = async () => {
	await screen.findByText("Portfolio · Portfolios");
	return within(rowOf("Portfolio · Portfolios")).findByRole("button", {
		name: "Remove",
	});
};

beforeEach(() => {
	reportUsage.mockClear();
});

/**
 * A System Admin on any licence removes the empty level above the Teams from its row, after a confirmation, and adds
 * it back from the box once Lighthouse holds the Teams only. A level that still holds units says how many to delete
 * first. Removing is reported as usage with the removed level's place; adding back is not.
 */
describe("LevelsBox removing and adding back the level above the Teams", () => {
	it("disables Remove on a level holding Portfolios and says how many to delete first, on the free tier too", async () => {
		openTheLevelsBox(
			aLevelServiceAnswering(() =>
				Promise.resolve([levelOne, levelTwoHolding(2)]),
			),
		);

		const remove = await removeOnLevelTwo();
		await waitFor(() => expect(remove).toBeDisabled());
		await userEvent.hover(remove.parentElement ?? remove);

		expect(
			await screen.findByText(
				"Delete the 2 Portfolios first to remove this level.",
			),
		).toBeInTheDocument();
		expect(
			within(rowOf("Team · Teams")).queryByRole("button", { name: "Remove" }),
		).toBeNull();
	});

	it("asks before removing an empty level and changes nothing when the admin cancels", async () => {
		const levelService = aLevelServiceAnswering(() =>
			Promise.resolve([levelOne, levelTwoHolding(0)]),
		);
		openTheLevelsBox(levelService);

		await userEvent.click(await removeOnLevelTwo());
		const dialog = await screen.findByRole("dialog");
		expect(dialog).toHaveTextContent(
			"Remove the Portfolio level? Lighthouse then shows Teams only.",
		);
		await userEvent.click(
			within(dialog).getByRole("button", { name: "Cancel" }),
		);

		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
		expect(levelService.removeLevelAbove).not.toHaveBeenCalled();
		expect(reportUsage).not.toHaveBeenCalled();
		expect(screen.getByText("Portfolio · Portfolios")).toBeInTheDocument();
	});

	it("removes the empty level once confirmed, reports it, and then shows one level", async () => {
		let removed = false;
		const levelService = aLevelServiceAnswering(() =>
			Promise.resolve(removed ? [levelOne] : [levelOne, levelTwoHolding(0)]),
		);
		levelService.removeLevelAbove = vi.fn(() => {
			removed = true;
			return Promise.resolve();
		});
		openTheLevelsBox(levelService);

		await userEvent.click(await removeOnLevelTwo());
		const dialog = await screen.findByRole("dialog");
		await userEvent.click(
			within(dialog).getByRole("button", { name: "Remove" }),
		);

		expect(
			await screen.findByText("Your organization has one level."),
		).toBeInTheDocument();
		expect(levelService.removeLevelAbove).toHaveBeenCalledTimes(1);
		expect(reportUsage).toHaveBeenCalledWith({
			name: "LevelRemoved",
			levelPlace: "Second",
		});
		expect(screen.queryByText("Portfolio · Portfolios")).toBeNull();
	});

	it("reports the removal of the empty top level of three on the third place", async () => {
		const programs: ILevel = {
			level: 3 as ILevel["level"],
			ordinal: 3,
			unitSingular: "Program",
			unitPlural: "Programs",
			itemSingular: "Change",
			itemPlural: "Changes",
			unitCount: 0,
		};
		const levelService = aLevelServiceAnswering(() =>
			Promise.resolve([levelOne, levelTwoHolding(2), programs]),
		);
		openTheLevelsBox(levelService);

		await userEvent.click(
			await within(
				(await screen.findByText("Program · Programs")).closest(
					"tr",
				) as HTMLElement,
			).findByRole("button", { name: "Remove" }),
		);
		await userEvent.click(
			within(await screen.findByRole("dialog")).getByRole("button", {
				name: "Remove",
			}),
		);

		await waitFor(() =>
			expect(reportUsage).toHaveBeenCalledWith({
				name: "LevelRemoved",
				levelPlace: "Third",
			}),
		);
		expect(levelService.removeLevelAbove).toHaveBeenCalledTimes(1);
	});

	it("keeps the confirmation open with Could not save. Try again. when the removal fails", async () => {
		const levelService = aLevelServiceAnswering(() =>
			Promise.resolve([levelOne, levelTwoHolding(0)]),
		);
		levelService.removeLevelAbove = vi
			.fn()
			.mockRejectedValue(new Error("refused"));
		openTheLevelsBox(levelService);

		await userEvent.click(await removeOnLevelTwo());
		const dialog = await screen.findByRole("dialog");
		await userEvent.click(
			within(dialog).getByRole("button", { name: "Remove" }),
		);

		expect(
			await within(dialog).findByText("Could not save. Try again."),
		).toBeInTheDocument();
		expect(reportUsage).not.toHaveBeenCalled();
	});

	it("shows level 1 only with one level and adds the level above back, without reporting usage", async () => {
		const levelService = aLevelServiceAnswering(() =>
			Promise.resolve([levelOne]),
		);
		openTheLevelsBox(levelService);

		expect(
			await screen.findByText("Your organization has one level."),
		).toBeInTheDocument();
		expect(screen.getByText("Team · Teams")).toBeInTheDocument();
		await userEvent.click(
			await screen.findByRole("button", {
				name: /^\+ Add a level above Teams$/,
			}),
		);

		await waitFor(() =>
			expect(levelService.addLevelAbove).toHaveBeenCalledTimes(1),
		);
		expect(reportUsage).not.toHaveBeenCalled();
	});

	it("shows Could not save. Try again. under the box and keeps Add when adding the level above fails", async () => {
		const levelService = aLevelServiceAnswering(() =>
			Promise.resolve([levelOne]),
		);
		levelService.addLevelAbove = vi
			.fn()
			.mockRejectedValue(new Error("refused"));
		openTheLevelsBox(levelService);

		await userEvent.click(
			await screen.findByRole("button", {
				name: /^\+ Add a level above Teams$/,
			}),
		);

		expect(
			await screen.findByText("Could not save. Try again."),
		).toBeInTheDocument();
		expect(
			screen.getByRole("button", { name: /^\+ Add a level above Teams$/ }),
		).toBeEnabled();
	});

	it("disables Add a level above while the add is on its way", async () => {
		const levelService = aLevelServiceAnswering(() =>
			Promise.resolve([levelOne]),
		);
		levelService.addLevelAbove = vi.fn(neverAnswered);
		openTheLevelsBox(levelService);

		const add = await screen.findByRole("button", {
			name: /^\+ Add a level above Teams$/,
		});
		await userEvent.click(add);

		await waitFor(() => expect(add).toBeDisabled());
		expect(levelService.addLevelAbove).toHaveBeenCalledTimes(1);
	});

	it("reads the levels again when the removal is refused because the level still holds Portfolios", async () => {
		const levelService = aLevelServiceAnswering(() =>
			Promise.resolve([levelOne, levelTwoHolding(0)]),
		);
		levelService.removeLevelAbove = vi
			.fn()
			.mockRejectedValue(
				new ApiError(
					409,
					"Delete the 1 Portfolios first to remove this level.",
					undefined,
					undefined,
					"level-holds-units",
				),
			);
		openTheLevelsBox(levelService);

		await userEvent.click(await removeOnLevelTwo());
		const askedBefore = vi.mocked(levelService.getLevels).mock.calls.length;
		await userEvent.click(
			within(await screen.findByRole("dialog")).getByRole("button", {
				name: "Remove",
			}),
		);

		await waitFor(() =>
			expect(
				vi.mocked(levelService.getLevels).mock.calls.length,
			).toBeGreaterThan(askedBefore),
		);
	});

	it("offers a viewer neither Remove nor Add a level above", async () => {
		openTheLevelsBox(
			aLevelServiceAnswering(() => Promise.resolve([levelOne])),
			aViewer,
		);

		await screen.findByText("Your organization has one level.");

		expect(
			screen.queryByRole("button", { name: /Add a level above/ }),
		).toBeNull();
		expect(screen.queryByRole("button", { name: "Remove" })).toBeNull();
	});
});

const renderTheHeader = (levels: Levels) => {
	const levelService = aLevelServiceAnswering(levels);
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	render(
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					rbacService: createMockRbacService(),
					updateSubscriptionService: createMockUpdateSubscriptionService(),
					levelService,
				})}
			>
				<TerminologyProvider>
					<MemoryRouter>
						<Header />
					</MemoryRouter>
				</TerminologyProvider>
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);
	return { levelService, queryClient };
};

const featuresLinks = () => screen.queryAllByRole("link", { name: "Features" });

/** Waits until the shared levels read has failed, so what is asserted next is the failure look and not the loading look. */
const untilTheLevelsReadFailed = (queryClient: QueryClient) =>
	waitFor(() =>
		expect(
			queryClient.getQueryState(pageFreshQueryKey(["levels"]))?.status,
		).toBe("error"),
	);

/**
 * While Lighthouse holds the Teams only, the header offers no way to Features. While the levels are on their way, or
 * when they could not be read, it keeps the two-level look, so an installation with two levels never flashes a
 * Teams-only header.
 */
describe("Header with the Teams only", () => {
	it("offers no Features link once the levels say there is one level", async () => {
		const { levelService } = renderTheHeader(() => Promise.resolve([levelOne]));

		await waitFor(() => expect(levelService.getLevels).toHaveBeenCalled());
		await screen.findAllByRole("link", { name: "Overview" });

		await waitFor(() => expect(featuresLinks()).toHaveLength(0));
	});

	it("keeps the Features link while the levels are on their way", async () => {
		const { levelService } = renderTheHeader(neverAnswered);

		await waitFor(() => expect(levelService.getLevels).toHaveBeenCalled());

		await waitFor(() => expect(featuresLinks().length).toBeGreaterThan(0));
	});

	it("keeps the Features link when the levels could not be read", async () => {
		const { queryClient } = renderTheHeader(() =>
			Promise.reject(new Error("refused")),
		);

		await untilTheLevelsReadFailed(queryClient);

		await waitFor(() => expect(featuresLinks().length).toBeGreaterThan(0));
	});
});
