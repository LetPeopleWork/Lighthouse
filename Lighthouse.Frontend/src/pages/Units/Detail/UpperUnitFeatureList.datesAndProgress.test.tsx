import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { DeliveriesChips } from "../../../components/Common/DataOverviewTable/DeliveriesChips";
import type { Delivery } from "../../../models/Delivery";
import { FeatureSchema, type IFeature } from "../../../models/Feature";
import { WhenForecast } from "../../../models/Forecasts/WhenForecast";
import type { IOutlookReason } from "../../../models/OutlookReason";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	aFeatureServiceAnswering,
	aList,
	aRow,
	DefaultTerms,
	NorthwindPlatform,
	renderAFeatureList,
	stubTheScreenSizeTheGridAsksFor,
} from "../../../tests/FeatureListTestKit";
import {
	createMockApiServiceContext,
	createMockDeliveryService,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import UpperUnitFeatureList from "./UpperUnitFeatureList";

const CANNOT_FORECAST = "Cannot forecast";

const TermsOfTheTenant: Record<string, string> = {
	...DefaultTerms,
	feature: "Bet",
	features: "Bets",
	workItem: "Task",
	workItems: "Tasks",
};

beforeEach(() => {
	stubTheScreenSizeTheGridAsksFor();
	localStorage.clear();
});

/** An item above the Teams: no work of its own per Team, only the items one level below it. */
const anItemAboveTheTeams = (
	id: number,
	name: string,
	{
		done,
		total,
		reasons = [],
	}: { done: number; total: number; reasons?: IOutlookReason[] },
): IFeature =>
	Object.assign(aRow(id, `CH-${id}`, name), {
		remainingWork: {},
		totalWork: {},
		progressDone: done,
		progressTotal: total,
		hasNoChildWorkItemsYet: total === 0,
		outlookReasons: reasons,
		teamsWithoutForecast: [],
		forecasts: [],
	});

const theRowOf = async (name: RegExp) =>
	await screen.findByRole("row", { name });

const hoverTheCannotForecastOf = async (row: HTMLElement) => {
	await userEvent.hover(within(row).getByText(CANNOT_FORECAST));
	return await screen.findByRole("tooltip");
};

describe("An item above the Teams shows how many items below it are done", () => {
	it("shows the done and the total of the items one level below, and a dash when it has none", async () => {
		await renderAFeatureList(
			<UpperUnitFeatureList upperUnit={NorthwindPlatform} unitLevel={2} />,
			{
				featureService: aFeatureServiceAnswering(
					Promise.resolve(
						aList([
							anItemAboveTheTeams(1, "Portal", { done: 3, total: 4 }),
							anItemAboveTheTeams(2, "Archive", { done: 0, total: 0 }),
						]),
					),
				),
			},
		);

		const portal = await theRowOf(/Portal/);
		const archive = await theRowOf(/Archive/);
		expect(
			within(portal).getByText(/3 of 4/),
			"Portal must show 3 of its 4 items done as its progress, counted one level below and not from Work Items.",
		).toBeInTheDocument();
		expect(
			within(archive).getByText("-"),
			"Archive has no items below it, so its progress must be a dash and never 0 of 0 or a missing count.",
		).toBeInTheDocument();
		expect(
			within(archive).queryByText(/Could not determine work/),
		).not.toBeInTheDocument();
	});
});

describe("An item above the Teams without a date says why in the instance's words", () => {
	it("shows Cannot forecast with every reason grouped in the tooltip", async () => {
		await renderAFeatureList(
			<UpperUnitFeatureList upperUnit={NorthwindPlatform} unitLevel={2} />,
			{
				terms: TermsOfTheTenant,
				featureService: aFeatureServiceAnswering(
					Promise.resolve(
						aList([
							anItemAboveTheTeams(3, "Billing", {
								done: 0,
								total: 4,
								reasons: [
									{ kind: "ItemHasNoWorkItems", count: 3, names: [] },
									{ kind: "TeamHasNoForecast", count: 1, names: ["Atlas"] },
								],
							}),
						]),
					),
				),
			},
		);

		const tooltip = await hoverTheCannotForecastOf(await theRowOf(/Billing/));

		expect(
			tooltip,
			"The tooltip must name the 3 items without Work Items once, in the tenant's words Bets and Tasks.",
		).toHaveTextContent(/3 Bets have no Tasks/);
		expect(
			tooltip,
			"The tooltip must also name the Team without a forecast.",
		).toHaveTextContent(/No throughput history for Atlas/);
	});

	it("shows Cannot forecast for an item whose only reason is that it has no items below it", async () => {
		await renderAFeatureList(
			<UpperUnitFeatureList upperUnit={NorthwindPlatform} unitLevel={2} />,
			{
				terms: TermsOfTheTenant,
				featureService: aFeatureServiceAnswering(
					Promise.resolve(
						aList([
							anItemAboveTheTeams(4, "Archive", {
								done: 0,
								total: 0,
								reasons: [{ kind: "ItemHasNoChildren", count: 2, names: [] }],
							}),
						]),
					),
				),
			},
		);

		const tooltip = await hoverTheCannotForecastOf(await theRowOf(/Archive/));

		expect(
			tooltip,
			"The tooltip must give the grouped line of the reason: the count and the tenant's word for the items.",
		).toHaveTextContent(/2 Bets have no/);
	});
});

describe("An item above the Teams with a date shows it instead of a reason", () => {
	it("shows the likely-by dates of an item with a forecast and no Cannot forecast, and the reason for one without", async () => {
		const dated = Object.assign(
			anItemAboveTheTeams(5, "Portal", { done: 3, total: 4 }),
			{
				forecasts: [
					Object.assign(new WhenForecast(), {
						probability: 85,
						expectedDate: new Date("2026-10-27T00:00:00Z"),
					}),
				],
			},
		);
		await renderAFeatureList(
			<UpperUnitFeatureList upperUnit={NorthwindPlatform} unitLevel={2} />,
			{
				featureService: aFeatureServiceAnswering(
					Promise.resolve(
						aList([
							dated,
							anItemAboveTheTeams(6, "Archive", {
								done: 0,
								total: 0,
								reasons: [{ kind: "ItemHasNoChildren", count: 1, names: [] }],
							}),
						]),
					),
				),
			},
		);

		const portal = await theRowOf(/Portal/);
		const archive = await theRowOf(/Archive/);
		expect(
			within(portal).getByTestId("feature-forecast-cell").textContent,
			"A dated item must show its likely-by date in the forecast cell.",
		).not.toBe("");
		expect(within(portal).queryByText(CANNOT_FORECAST)).not.toBeInTheDocument();
		expect(within(archive).getByText(CANNOT_FORECAST)).toBeInTheDocument();
	});
});

describe("The page reads the reasons and the progress under the names the backend sends", () => {
	it("parses the wire names of a row", () => {
		const row = FeatureSchema.parse({
			name: "Search",
			id: 3,
			referenceId: "CH-3",
			state: "In Progress",
			type: "Change",
			stateCategory: "Doing",
			lastUpdated: "2026-10-02T09:00:00Z",
			startedDate: null,
			closedDate: null,
			cycleTime: 0,
			workItemAge: 0,
			size: 0,
			owningTeam: "",
			isUsingDefaultFeatureSize: false,
			parentWorkItemReference: "",
			remainingWork: {},
			totalWork: {},
			forecasts: [],
			progressDone: 0,
			progressTotal: 3,
			outlookReasons: [
				{ kind: "TeamHasNoForecast", count: 1, names: ["Comet"] },
			],
		});

		expect(row.progressTotal).toBe(3);
		expect(row.outlookReasons).toEqual([
			{ kind: "TeamHasNoForecast", count: 1, names: ["Comet"] },
		]);
	});
});

describe("A Delivery without a date says why in the instance's words", () => {
	const aDeliveryWithoutADate = (reasons: IOutlookReason[]): Delivery =>
		({
			id: 1,
			name: "Q4 release",
			date: "2026-10-27T00:00:00Z",
			portfolioId: 100,
			features: [1],
			likelihoodPercentage: null,
			teamsWithoutForecast: [],
			outlookReasons: reasons,
			remainingWork: 0,
			totalWork: 0,
			featureLikelihoods: [],
			hasSufficientData: true,
			getFeatureCount: () => 1,
		}) as unknown as Delivery;

	it("shows Cannot forecast with the grouped reasons in the tooltip", async () => {
		const deliveryService = {
			...createMockDeliveryService(),
			getByPortfolio: vi.fn().mockResolvedValue({
				active: [
					aDeliveryWithoutADate([
						{ kind: "ItemHasNoWorkItems", count: 1, names: [] },
						{ kind: "TeamHasNoForecast", count: 1, names: ["Atlas"] },
					]),
				],
				archived: [],
			}),
		};
		const queryClient = new QueryClient({
			defaultOptions: { queries: { retry: false } },
		});
		render(
			<MemoryRouter>
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider
						value={createMockApiServiceContext({
							deliveryService,
							terminologyService: {
								...createMockTerminologyService(),
								getAllTerminology: vi.fn().mockResolvedValue(
									Object.entries(TermsOfTheTenant).map(
										([key, value], index) => ({
											id: index + 1,
											key,
											defaultValue: value,
											description: "",
											value,
										}),
									),
								),
							},
						})}
					>
						<TerminologyProvider>
							<DeliveriesChips portfolioId={100} />
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</QueryClientProvider>
			</MemoryRouter>,
		);

		const chip = await screen.findByText(/Q4 release .*Cannot forecast/);
		await userEvent.hover(chip);
		const tooltip = await screen.findByRole("tooltip");

		expect(tooltip).toHaveTextContent(/1 Bet has no Tasks/);
		expect(tooltip).toHaveTextContent(/No throughput history for Atlas/);
	});
});
