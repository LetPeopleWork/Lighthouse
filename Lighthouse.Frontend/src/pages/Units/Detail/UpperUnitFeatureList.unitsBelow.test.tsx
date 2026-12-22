import { screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IFeature } from "../../../models/Feature";
import type { IWorkItem } from "../../../models/WorkItem";
import {
	aFeatureServiceAnswering,
	aList,
	aRow,
	NorthwindPlatform,
	renderAFeatureList,
	stubTheScreenSizeTheGridAsksFor,
} from "../../../tests/FeatureListTestKit";
import { aWorkItem } from "../../../tests/WorkItemsDialogTestKit";
import UpperUnitFeatureList from "./UpperUnitFeatureList";

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: false },
		isLoading: false,
	}),
}));

beforeEach(() => {
	stubTheScreenSizeTheGridAsksFor();
	localStorage.clear();
});

interface UnitBelow {
	id: number;
	name: string;
	level: number;
	done: number;
	total: number;
}

const Contoso: UnitBelow = {
	id: 7,
	name: "Contoso",
	level: 2,
	done: 1,
	total: 2,
};
const Northwind: UnitBelow = {
	id: 9,
	name: "Northwind",
	level: 3,
	done: 0,
	total: 3,
};

/** An item above the Teams: it holds no Team work, and says which units below hold its items. */
const anInitiative = (
	id: number,
	name: string,
	{
		done,
		total,
		unitsBelow,
	}: { done: number; total: number; unitsBelow: UnitBelow[] },
): IFeature =>
	Object.assign(aRow(id, `IN-${id}`, name), {
		remainingWork: {},
		totalWork: {},
		progressDone: done,
		progressTotal: total,
		unitsBelow,
		teamsWithoutForecast: [],
		outlookReasons: [],
	});

/** The items of the Initiative called Search: four, of which one is done. */
const searchInitiative = (unitsBelow: UnitBelow[]) =>
	anInitiative(5, "Search", { done: 1, total: 4, unitsBelow });

const showTheItemsOf = async (
	item: IFeature,
	unitLevel = 3,
	children: IWorkItem[] = [],
	levels?: Parameters<typeof renderAFeatureList>[1]["levels"],
) => {
	const featureService = aFeatureServiceAnswering(
		Promise.resolve(aList([item])),
	);
	featureService.getFeatureWorkItems = vi
		.fn()
		.mockResolvedValue({ items: children, hiddenCount: 0 });
	await renderAFeatureList(
		<UpperUnitFeatureList
			upperUnit={NorthwindPlatform}
			unitLevel={unitLevel}
		/>,
		{ featureService, levels },
	);
	const row = await screen.findByRole("row", { name: /Search/ });
	const progress = row.querySelector<HTMLElement>('[data-field="progress"]');
	if (!progress) throw new Error("The row has no Progress cell.");
	return { progress, featureService };
};

describe("The progress of an item above the Teams, unit by unit", () => {
	it.each([2, 3, 10])(
		"shows Overall and a named link per unit below that the reader may open, on level %i",
		async (unitLevel) => {
			const { progress } = await showTheItemsOf(
				searchInitiative([Contoso]),
				unitLevel,
			);

			expect(
				within(progress).getByRole("button", { name: "Overall Progress" }),
				"Overall must carry the details icon, since the unit below holds fewer items than the Initiative has.",
			).toBeInTheDocument();
			expect(
				within(progress).getByText("25% (1/4)"),
				"Overall must count all four items of the Initiative, including those held by a unit the reader may not open.",
			).toBeInTheDocument();
			expect(
				within(progress).getByRole("link", { name: "Contoso" }),
				"The unit below must be named as a link to its own page.",
			).toHaveAttribute("href", "/levels/2/units/7");
			expect(
				within(progress).getByText("50% (1/2)"),
				"The unit's own row must show how many of its items are done.",
			).toBeInTheDocument();
			expect(
				within(progress).getAllByRole("button"),
				"Only Overall carries the details icon; the unit's row has a name link and no icon.",
			).toHaveLength(1);
			expect(
				within(progress).queryByText(/1 of 4/),
				"The progress must be drawn as bars like level 2's Teams, not as a bare count.",
			).not.toBeInTheDocument();
		},
	);

	it("shows only the unit, with the details icon, when it holds every item of the Initiative", async () => {
		const { progress } = await showTheItemsOf(
			searchInitiative([{ ...Contoso, done: 1, total: 4 }]),
		);

		expect(
			within(progress).getByRole("button", { name: "Contoso" }),
			"A single unit holding every item replaces Overall and carries the details icon.",
		).toBeInTheDocument();
		expect(
			within(progress).getByRole("link", { name: "Contoso" }),
			"The unit that replaces Overall is still named as a link to its page.",
		).toHaveAttribute("href", "/levels/2/units/7");
		expect(within(progress).queryByText("Overall Progress")).toBeNull();
	});

	it("shows Overall and one row per unit below, with the icon on Overall only, when several hold items", async () => {
		const { progress } = await showTheItemsOf(
			searchInitiative([Contoso, Northwind]),
		);

		expect(
			within(progress)
				.getAllByRole("link")
				.map((link) => link.textContent),
			"Every unit below that holds items must have its own named link, in the order the list gives.",
		).toEqual(["Contoso", "Northwind"]);
		expect(within(progress).getAllByRole("link")[1]).toHaveAttribute(
			"href",
			"/levels/3/units/9",
		);
		expect(
			within(progress)
				.getAllByRole("button")
				.map((button) => button.textContent),
			"The details icon sits on Overall alone, never on a unit's row.",
		).toEqual(["Overall Progress"]);
	});

	it("shows Overall alone with its icon when the reader may open none of the units below", async () => {
		const { progress } = await showTheItemsOf(searchInitiative([]));

		expect(within(progress).getByText("25% (1/4)")).toBeInTheDocument();
		expect(
			within(progress).getByRole("button", { name: "Overall Progress" }),
		).toBeInTheDocument();
		expect(
			within(progress).queryAllByRole("link"),
			"No unit is named when none may be opened.",
		).toHaveLength(0);
	});

	it("shows Overall alone when the only unit below holds no work", async () => {
		const { progress } = await showTheItemsOf(
			searchInitiative([{ ...Contoso, done: 0, total: 0 }]),
		);

		expect(
			within(progress).getByRole("button", { name: "Overall Progress" }),
		).toBeInTheDocument();
		expect(within(progress).getByText("25% (1/4)")).toBeInTheDocument();
		expect(
			within(progress).queryByRole("link", { name: "Contoso" }),
			"A unit with no work gets no row of its own.",
		).not.toBeInTheDocument();
	});

	it("opens all the items of the Initiative from Overall, not only those one unit holds", async () => {
		const children = [
			aWorkItem({ referenceId: "ST-11", name: "Pay by invoice" }),
			aWorkItem({ referenceId: "ST-21", name: "Synonyms" }),
		];
		const { progress, featureService } = await showTheItemsOf(
			searchInitiative([Contoso, Northwind]),
			3,
			children,
		);

		await userEvent.click(
			within(progress).getByRole("button", { name: "Overall Progress" }),
		);

		const dialog = await screen.findByRole("dialog");
		expect(await within(dialog).findByText("Pay by invoice")).toBeVisible();
		expect(within(dialog).getByText("Synonyms")).toBeVisible();
		expect(
			featureService.getFeatureWorkItems,
			"The dialog must ask for the children of the Initiative itself.",
		).toHaveBeenCalledWith(5);
	});

	it("names the items below in the title of the details, in the words of the level below", async () => {
		const aLevel = (level: number, singular: string, plural: string) => ({
			level,
			ordinal: level,
			unitSingular: "Unit",
			unitPlural: "Units",
			itemSingular: singular,
			itemPlural: plural,
			unitCount: 0,
		});
		const { progress } = await showTheItemsOf(
			searchInitiative([Contoso, Northwind]),
			3,
			[aWorkItem({ referenceId: "EP-1", name: "Synonyms" })],
			[
				aLevel(1, "Work Item", "Work Items"),
				aLevel(2, "Epic", "Epics"),
				aLevel(3, "Change", "Changes"),
			],
		);

		await userEvent.click(
			within(progress).getByRole("button", { name: "Overall Progress" }),
		);

		const dialog = await screen.findByRole("dialog");
		expect(
			await within(dialog).findByText(/Search Epics$/),
			"The title of an upper item's details names the level below, not Work Items.",
		).toBeVisible();
	});
});
