import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { ReactElement } from "react";
import { describe, expect, it, vi } from "vitest";
import ForecastedStartCell from "../../../../../components/Common/FeatureListDataGrid/ForecastedStartCell";
import { FeatureLikelihoodChip } from "../../../../../components/Common/Forecasts/FeatureLikelihoodChip";
import { Delivery } from "../../../../../models/Delivery";
import { Feature } from "../../../../../models/Feature";
import { WhenForecast } from "../../../../../models/Forecasts/WhenForecast";
import type { IOutlookReason } from "../../../../../models/OutlookReason";
import { ApiServiceContext } from "../../../../../services/Api/ApiServiceContext";
import { makeArchivedDelivery } from "../../../../../tests/ArchivedDeliveryFixture";
import { DefaultWarningTerms } from "../../../../../tests/FeatureListTestKit";
import { createMockApiServiceContext } from "../../../../../tests/MockApiServiceProvider";
import { outlookReasonLines } from "../../../../../utils/forecast/outlookReasonLines";
import ArchivedDeliveriesSection from "./ArchivedDeliveriesSection";
import { buildDeliveryExportTable } from "./deliveryExportTable";
import DeliveryTimelineTab from "./timeline/DeliveryTimelineTab";

vi.mock("../../../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
		isLoading: false,
	}),
}));

vi.mock("./timeline/DeliveryGanttChart", () => ({
	default: () => <div data-testid="delivery-gantt" />,
}));

const spreadFrom = (day: number) =>
	[50, 70, 85, 95].map((probability, step) =>
		WhenForecast.new(probability, new Date(2026, 9, day + step)),
	);

const teamsWithoutHistory = (
	count: number,
	...names: string[]
): IOutlookReason => ({
	kind: "TeamHasNoForecast",
	count,
	names,
});

/** An item as the server answers it: Teams hold it back, and only those the reader may read are named. */
const itemHeldBackBy = (reason: IOutlookReason): Feature => {
	const item = Object.assign(new Feature(), {
		id: 11,
		name: "Pay by invoice",
		referenceId: "FTR-11",
		state: "Doing",
		stateCategory: "Doing",
		remainingWork: { 1: 4 },
		totalWork: { 1: 10 },
		forecasts: [],
		startForecast: { source: "Forecast", percentiles: spreadFrom(1) },
		teamsWithoutForecast: reason.names,
		outlookReasons: [reason],
	} satisfies Partial<Feature>);
	// The server sends no closed date for an open item; a new Feature starts with today's.
	Reflect.deleteProperty(item, "closedDate");
	return item;
};

const show = (ui: ReactElement) =>
	render(
		<ApiServiceContext.Provider value={createMockApiServiceContext({})}>
			{ui}
		</ApiServiceContext.Provider>,
	);

const showTheStart = (reason: IOutlookReason) => {
	show(<ForecastedStartCell feature={itemHeldBackBy(reason)} />);
};

const showTheLikelihood = (reason: IOutlookReason) => {
	const featureLikelihood = {
		featureId: 11,
		likelihoodPercentage: null,
		teamsWithoutForecast: reason.names,
		outlookReasons: [reason],
	};
	show(
		<FeatureLikelihoodChip
			featureLikelihood={featureLikelihood}
			hasRemainingWork={true}
		/>,
	);
};

const showTheArchivedDelivery = async (reason: IOutlookReason) => {
	show(
		<ArchivedDeliveriesSection
			archivedDeliveries={[
				makeArchivedDelivery({
					likelihoodPercentage: null,
					teamsWithoutForecast: reason.names,
					outlookReasons: [reason],
					featureBreakdown: [],
				}),
			]}
			canEdit={false}
			onDelete={vi.fn()}
			onUnarchive={vi.fn()}
		/>,
	);
	await userEvent.click(
		screen.getByRole("button", { name: /Archived Deliveries/ }),
	);
};

const showTheTimeline = (reason: IOutlookReason) => {
	show(
		<DeliveryTimelineTab
			features={[itemHeldBackBy(reason)]}
			featuresTerm="Features"
			teams={[]}
			terms={DefaultWarningTerms}
		/>,
	);
};

/** The sentence as a reader gets it: written on the page, or as the tooltip of what it explains. */
const theExplanation = (sentence: string) => [
	...screen.queryAllByText(sentence),
	...screen.queryAllByTitle(sentence),
	...screen.queryAllByLabelText(sentence),
];

const PLACES = [
	{ place: "start column", says: "Cannot forecast", open: showTheStart },
	{ place: "likelihood", says: "Cannot forecast", open: showTheLikelihood },
	{
		place: "archived Delivery",
		says: "Cannot forecast",
		open: showTheArchivedDelivery,
	},
	{
		place: "timeline",
		says: "Not on the timeline (1)",
		open: showTheTimeline,
	},
];

describe("an item held back by Teams the reader may not read", () => {
	it.each(PLACES)(
		'says "$says" in the $place and "No throughput history for 2 Teams." when no Team may be named',
		async ({ says, open }) => {
			await open(teamsWithoutHistory(2));

			expect(screen.getByText(says)).toBeInTheDocument();
			expect(
				theExplanation("No throughput history for 2 Teams."),
			).not.toHaveLength(0);
		},
	);

	it.each(PLACES)(
		'says "No throughput history for Atlas and 2 more Teams." in the $place when only Atlas may be named',
		async ({ open }) => {
			await open(teamsWithoutHistory(3, "Atlas"));

			expect(
				theExplanation("No throughput history for Atlas and 2 more Teams."),
			).not.toHaveLength(0);
		},
	);

	it('says "No throughput history for Atlas, Borealis and 1 more Team." for the likelihood when two of three Teams may be named', () => {
		showTheLikelihood(teamsWithoutHistory(3, "Atlas", "Borealis"));

		expect(
			theExplanation(
				"No throughput history for Atlas, Borealis and 1 more Team.",
			),
		).not.toHaveLength(0);
	});

	it('exports "Cannot forecast" for each forecast date', () => {
		const delivery = Object.assign(new Delivery(), {
			name: "Winter release",
			date: "2026-12-01T00:00:00",
			likelihoodPercentage: null,
			completionDates: [],
			featureLikelihoods: [],
		});

		const table = buildDeliveryExportTable(
			delivery,
			[itemHeldBackBy(teamsWithoutHistory(2))],
			[],
			{ ...DefaultWarningTerms, deliveryTerm: "Delivery", teamTerm: "Team" },
		);

		const dates = table.headers.flatMap((header, column) =>
			header.startsWith("Forecast ") ? [table.rows[1][column]] : [],
		);
		expect(dates).toEqual([
			"Cannot forecast",
			"Cannot forecast",
			"Cannot forecast",
			"Cannot forecast",
		]);
	});

	it("keeps the forecast start of an item that only has no Work Items yet", () => {
		const item = itemHeldBackBy({
			kind: "ItemHasNoWorkItems",
			count: 1,
			names: [],
		});

		show(<ForecastedStartCell feature={item} />);

		expect(screen.queryByText("Cannot forecast")).not.toBeInTheDocument();
		expect(
			screen.getByText(new Date(2026, 9, 3).toLocaleDateString()),
		).toBeInTheDocument();
	});
});

describe("the words for Teams that may not be named", () => {
	const words = {
		feature: "Bet",
		features: "Bets",
		workItems: "Tasks",
		team: "Crew",
		teams: "Crews",
	};

	it.each([
		[
			"No throughput history for Atlas and 1 more Crew.",
			teamsWithoutHistory(2, "Atlas"),
		],
		[
			"No throughput history for Atlas and 2 more Crews.",
			teamsWithoutHistory(3, "Atlas"),
		],
	])('are "%s" where Teams are called Crews', (sentence, reason) => {
		expect(outlookReasonLines([reason], words)).toEqual([sentence]);
	});
});
