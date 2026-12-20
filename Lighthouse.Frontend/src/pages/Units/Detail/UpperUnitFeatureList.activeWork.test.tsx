import { screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import type { IFeatureList } from "../../../models/FeatureList";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import {
	Atlas,
	aFeatureServiceAnswering,
	aList,
	aRow,
	RenamedTerms,
	renderAFeatureList,
	stubTheScreenSizeTheGridAsksFor,
} from "../../../tests/FeatureListTestKit";
import UpperUnitFeatureList from "./UpperUnitFeatureList";

beforeEach(() => {
	stubTheScreenSizeTheGridAsksFor();
	localStorage.clear();
});

/** A tenant with a third level whose items are Epics; its Teams are Squads. */
const LevelsUpToEpics = [
	{
		level: 1,
		ordinal: 1,
		unitSingular: "Squad",
		unitPlural: "Squads",
		itemSingular: "Work Item",
		itemPlural: "Work Items",
		unitCount: 0,
	},
	{
		level: 2,
		ordinal: 2,
		unitSingular: "Program",
		unitPlural: "Programs",
		itemSingular: "Bet",
		itemPlural: "Bets",
		unitCount: 0,
	},
	{
		level: 3,
		ordinal: 3,
		unitSingular: "Value Stream",
		unitPlural: "Value Streams",
		itemSingular: "Epic",
		itemPlural: "Epics",
		unitCount: 0,
	},
];

const Growth = Object.assign(new Portfolio(), {
	id: 8,
	name: "Growth",
	features: [],
	involvedTeams: [Atlas],
});

/**
 * Three Epics of a level-3 unit: Billing is worked on only by a Team the reader may not see, Search by nobody, and
 * Checkout by Atlas. The answer names Atlas for Checkout and marks Billing as active through hidden Teams.
 */
const TheEpicsOfGrowth = {
	...aList(
		[
			aRow(41, "CH-2", "Billing"),
			aRow(42, "CH-4", "Search"),
			aRow(43, "CH-1", "Checkout"),
		],
		{ activeWork: [{ teamId: Atlas.id, featureReferenceIds: ["CH-1"] }] },
	),
	activeThroughUnreadableTeams: ["CH-2"],
} as IFeatureList;

const renderTheEpicsOfGrowth = () =>
	renderAFeatureList(
		<UpperUnitFeatureList upperUnit={Growth} unitLevel={3} />,
		{
			featureService: aFeatureServiceAnswering(
				Promise.resolve(TheEpicsOfGrowth),
			),
			terms: RenamedTerms,
			levels: LevelsUpToEpics,
		},
	);

const theRowOf = async (name: string) => {
	const cell = await screen.findByText(new RegExp(name));
	const row = cell.closest<HTMLElement>('[role="row"]');
	if (!row) throw new Error(`${name} is not shown in a row of the list.`);
	return row;
};

/** What the Active Work cell of an item shows: which icon, and on hover the sentence and its links. */
const theActiveWorkOf = async (name: string) => {
	const cell = (await theRowOf(name)).querySelector<HTMLElement>(
		'[data-field="activeWork"]',
	);
	if (!cell) throw new Error(`The row of ${name} has no Active Work cell.`);
	const indicator = within(cell).getByRole("button");
	await userEvent.hover(indicator);
	const tooltip = await screen.findByRole("tooltip");
	const shown = {
		icon: indicator.dataset.testid,
		text: tooltip.textContent,
		links: within(tooltip)
			.queryAllByRole("link")
			.map((link) => link.getAttribute("href")),
	};
	await userEvent.unhover(indicator);
	return shown;
};

const theOrderOfTheRows = () =>
	screen
		.getAllByRole("row")
		.map((row) => row.dataset.id)
		.filter((id) => id !== undefined);

describe("The Active Work column of a unit's items on a level above the Teams", () => {
	it("shows each Epic active or idle, naming only the Squads the reader may see", async () => {
		await renderTheEpicsOfGrowth();

		const checkout = await theActiveWorkOf("Checkout");
		const billing = await theActiveWorkOf("Billing");
		const search = await theActiveWorkOf("Search");

		expect
			.soft(
				checkout,
				"An Epic worked on by a Squad the reader may see must show as active and name that Squad, as a link to its page, in the level's word for the item.",
			)
			.toEqual({
				icon: "active-work-indicator",
				text: "This Epic is actively being worked on by: Atlas",
				links: ["/levels/1/units/1"],
			});
		expect
			.soft(
				billing,
				"An Epic worked on only by Squads the reader may not see must still show as active, and name no Squad.",
			)
			.toEqual({
				icon: "active-work-indicator",
				text: "This Epic is actively being worked on.",
				links: [],
			});
		expect
			.soft(
				search,
				"An Epic nobody works on must show the hourglass and say so in the tenant's words.",
			)
			.toEqual({
				icon: "no-active-work",
				text: "No Squads are currently working on this Epic",
				links: [],
			});
	});

	it("sorts the Epics active through hidden Squads with the other active Epics", async () => {
		await renderTheEpicsOfGrowth();
		await theRowOf("Checkout");

		const header = screen.getByRole("columnheader", { name: /Active Work/ });

		await userEvent.click(header);

		const direction = header.getAttribute("aria-sort");
		const order = theOrderOfTheRows();
		const idleAt = direction === "ascending" ? 0 : order.length - 1;

		expect(
			{
				direction,
				idle: order[idleAt],
				active: order
					.filter((_, index) => index !== idleAt)
					.sort((a, b) => a.localeCompare(b)),
			},
			`Sorted by Active Work, the idle Epic Search (42) must sit first when ascending and last when descending, with Billing (41) and Checkout (43) together as active; the rows came ${direction} in the order ${order.join(", ")}.`,
		).toEqual({
			direction: expect.stringMatching(/^(ascending|descending)$/),
			idle: "42",
			active: ["41", "43"],
		});
	});
});
