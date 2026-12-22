import {
	notifyManager,
	QueryClient,
	QueryClientProvider,
} from "@tanstack/react-query";
import { act, render, screen, within } from "@testing-library/react";
import userEvent, { type UserEvent } from "@testing-library/user-event";
import type { ReactElement } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Delivery } from "../../../models/Delivery";
import { Feature } from "../../../models/Feature";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { Team } from "../../../models/Team/Team";
import DeliverySection from "../../../pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection";
import LeafUnitFeatureList from "../../../pages/Teams/Detail/LeafUnitFeatureList";
import UpperUnitFeatureList from "../../../pages/Units/Detail/UpperUnitFeatureList";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { FeatureService } from "../../../services/Api/FeatureService";
import { deferred } from "../../../tests/HeldMetricsService";
import {
	createMockApiServiceContext,
	createMockFeatureService,
	createMockTeamMetricsService,
} from "../../../tests/MockApiServiceProvider";
import {
	day,
	rowOrder,
	theDialog,
} from "../../../tests/WorkItemsDialogTestKit";

// The server's answers are given as they travel, so the page, its request and what it reads from the
// answer are tested together.
const server = vi.hoisted(() => ({ get: vi.fn() }));
vi.mock("axios", async (importOriginal) => {
	const { default: axios } = await importOriginal<typeof import("axios")>();
	return {
		default: {
			...axios,
			create: () => ({ ...axios.create(), get: server.get }),
		},
	};
});

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: false },
		isLoading: false,
	}),
}));

// The query library tells components about an answer on a later timer tick, which act() does not
// wait for. Telling them in the same tick lets each answered request show before the next step.
notifyManager.setScheduler(queueMicrotask);

const ANY_HIDDEN_LINE = /more items? you can't open/;

const zenith = (() => {
	const team = new Team();
	team.name = "Team Zenith";
	team.id = 1;
	team.portfolios = [];
	team.features = [{ id: 1, name: "Checkout revamp" }];
	team.featureWip = 1;
	team.lastUpdated = day("2026-10-01");
	return team;
})();

const checkoutRevamp = (() => {
	const feature = new Feature();
	feature.id = 1;
	feature.referenceId = "FTR-1";
	feature.name = "Checkout revamp";
	feature.state = "In Progress";
	feature.stateCategory = "Doing";
	feature.lastUpdated = day("2026-10-01");
	feature.isUsingDefaultFeatureSize = false;
	feature.projects = [];
	feature.remainingWork = { 1: 3 };
	feature.totalWork = { 1: 5 };
	feature.forecasts = [];
	feature.startedDate = day("2026-09-01");
	feature.closedDate = new Date(0);
	feature.url = "";
	return feature;
})();

const oceanExplorer = (() => {
	const portfolio = new Portfolio();
	portfolio.name = "Ocean Explorer";
	portfolio.id = 1;
	portfolio.involvedTeams = [zenith];
	portfolio.features = [{ id: 1, name: "Checkout revamp" }];
	portfolio.lastUpdated = day("2026-10-01");
	return portfolio;
})();

const springRelease = (() => {
	const delivery = new Delivery();
	delivery.id = 1;
	delivery.name = "Spring release";
	delivery.date = day("2026-12-01").toISOString();
	delivery.features = [1];
	delivery.likelihoodPercentage = 75;
	delivery.progress = 40;
	delivery.remainingWork = 3;
	delivery.totalWork = 5;
	delivery.featureLikelihoods = [{ featureId: 1, likelihoodPercentage: 75 }];
	delivery.completionDates = [];
	return delivery;
})();

/** One child as the server sends it: a child nobody has started has no dates, no address and no estimate. */
const aChildNotStarted = (id: number, referenceId: string, name: string) => ({
	id,
	referenceId,
	name,
	type: "Feature",
	state: "To Do",
	stateCategory: "ToDo",
	url: null,
	startedDate: null,
	closedDate: null,
	cycleTime: 0,
	namedCycleTimes: [],
	workItemAge: 0,
	parentWorkItemReference: "FTR-1",
	isBlocked: false,
	blockedSince: null,
	currentStateEnteredAt: null,
	approximate: false,
	estimate: null,
});

const twoChildren = [
	aChildNotStarted(11, "ST-11", "Pay by invoice"),
	aChildNotStarted(12, "ST-12", "Address search"),
];

let answers: ReturnType<typeof deferred<{ data: unknown }>>[] = [];

beforeEach(() => {
	localStorage.clear();
	answers = [];
	server.get.mockReset();
	server.get.mockImplementation((address: string) => {
		if (address !== "/features/1/workitems") {
			throw new Error(`Nothing on the server answers ${address}`);
		}
		const answer = deferred<{ data: unknown }>();
		answers.push(answer);
		return answer.promise;
	});
});

function showWithin(list: ReactElement): void {
	const overTheWire = new FeatureService();
	const featureService = createMockFeatureService();
	featureService.getFeatureList = vi.fn().mockResolvedValue({
		features: [checkoutRevamp],
		parents: [],
		activeWork: [],
	});
	featureService.getFeaturesByReferences = vi.fn().mockResolvedValue([]);
	featureService.getFeatureWorkItems = (featureId) =>
		overTheWire.getFeatureWorkItems(featureId);
	const teamMetricsService = createMockTeamMetricsService();
	teamMetricsService.getFeaturesInProgress = vi
		.fn()
		.mockResolvedValue([checkoutRevamp]);
	render(
		<QueryClientProvider
			client={
				new QueryClient({ defaultOptions: { queries: { retry: false } } })
			}
		>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					featureService,
					teamMetricsService,
				})}
			>
				<MemoryRouter>{list}</MemoryRouter>
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);
}

const showTheTeamsList = () =>
	showWithin(<LeafUnitFeatureList leafUnit={zenith} />);

/** The three places a Feature's progress bar opens its children. */
const everyFeatureList: [string, () => void][] = [
	["the Team's Feature list", showTheTeamsList],
	[
		"the Portfolio's Feature list",
		() =>
			showWithin(
				<UpperUnitFeatureList upperUnit={oceanExplorer} unitLevel={2} />,
			),
	],
	[
		"a Delivery's Features",
		() =>
			showWithin(
				<DeliverySection
					delivery={springRelease}
					features={[checkoutRevamp]}
					isExpanded
					isLoadingFeatures={false}
					onToggleExpanded={() => {}}
					onDelete={() => {}}
					onEdit={() => {}}
					teams={[{ id: zenith.id, name: zenith.name }]}
				/>,
			),
	],
];

async function theReaderOpensTheChildren(user: UserEvent): Promise<void> {
	const row = (await screen.findByText(/^FTR-1\b/)).closest(
		'[role="row"]',
	) as HTMLElement;
	await user.click(within(row).getByRole("button", { name: "Team Zenith" }));
}

async function theReaderClosesTheDialog(user: UserEvent): Promise<void> {
	await user.click(within(theDialog()).getByLabelText("Close"));
}

async function theServerAnswers(
	items: unknown[],
	hiddenCount: number,
): Promise<void> {
	await act(async () =>
		answers.at(-1)?.resolve({ data: { items, hiddenCount } }),
	);
}

const inTheDialog = (text: string | RegExp): HTMLElement | null =>
	within(theDialog()).queryByText(text);

const theTable = (): HTMLElement | null =>
	theDialog().querySelector<HTMLElement>(".MuiDataGrid-root");

describe("the children of a Feature the reader may not open", () => {
	it.each(everyFeatureList)(
		`%s: "3 more items you can't open" stands as plain text under the children the reader may open`,
		async (_, showTheList) => {
			const user = userEvent.setup();
			showTheList();
			await theReaderOpensTheChildren(user);

			await theServerAnswers(twoChildren, 3);

			const line = inTheDialog("3 more items you can't open");
			expect(line).toBeInTheDocument();
			expect(new Set(rowOrder())).toEqual(new Set(["ST-11", "ST-12"]));
			expect(theTable()?.compareDocumentPosition(line as HTMLElement)).toBe(
				Node.DOCUMENT_POSITION_FOLLOWING,
			);
			expect(line?.closest("a, button")).toBeNull();
			expect(line?.parentElement?.querySelector(":scope > svg")).toBeNull();
		},
	);

	it(`one hidden child reads "1 more item you can't open"`, async () => {
		const user = userEvent.setup();
		showTheTeamsList();
		await theReaderOpensTheChildren(user);

		await theServerAnswers(twoChildren, 1);

		expect(inTheDialog("1 more item you can't open")).toBeInTheDocument();
	});

	it(`only "3 more items you can't open" shows when the reader may open none of them, without "No items to display"`, async () => {
		const user = userEvent.setup();
		showTheTeamsList();
		await theReaderOpensTheChildren(user);

		await theServerAnswers([], 3);

		expect(inTheDialog("3 more items you can't open")).toBeInTheDocument();
		expect(inTheDialog("No items to display")).toBeNull();
		expect(theTable()).toBeNull();
	});

	it("no line shows under the children when none is hidden", async () => {
		const user = userEvent.setup();
		showTheTeamsList();
		await theReaderOpensTheChildren(user);

		await theServerAnswers(twoChildren, 0);

		expect(new Set(rowOrder())).toEqual(new Set(["ST-11", "ST-12"]));
		expect(inTheDialog(ANY_HIDDEN_LINE)).toBeNull();
	});

	it(`a Feature with no children at all still reads "No items to display", with no line`, async () => {
		const user = userEvent.setup();
		showTheTeamsList();
		await theReaderOpensTheChildren(user);

		await theServerAnswers([], 0);

		expect(inTheDialog("No items to display")).toBeInTheDocument();
		expect(inTheDialog(ANY_HIDDEN_LINE)).toBeNull();
	});

	it("the line of the last answer is gone while the children load again and when they couldn't be loaded", async () => {
		const user = userEvent.setup();
		showTheTeamsList();
		await theReaderOpensTheChildren(user);
		await theServerAnswers(twoChildren, 3);
		expect(inTheDialog("3 more items you can't open")).toBeInTheDocument();
		await theReaderClosesTheDialog(user);

		await theReaderOpensTheChildren(user);

		expect(theDialog().querySelector('[role="progressbar"]')).not.toBeNull();
		expect(inTheDialog(ANY_HIDDEN_LINE)).toBeNull();

		await act(async () => answers[1].reject(new Error("the server is away")));

		expect(
			inTheDialog(
				"These Work Items couldn't be loaded. Close and reopen to try again.",
			),
		).toBeInTheDocument();
		expect(inTheDialog(ANY_HIDDEN_LINE)).toBeNull();
	});
});
