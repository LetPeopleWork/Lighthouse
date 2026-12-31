import { screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IFeatureList } from "../../../models/FeatureList";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import type { IFeatureService } from "../../../services/Api/FeatureService";
import {
	aFeatureServiceAnswering,
	aList,
	aRow,
	renderAFeatureList,
	stubTheScreenSizeTheGridAsksFor,
} from "../../../tests/FeatureListTestKit";
import UpperUnitFeatureList from "./UpperUnitFeatureList";

beforeEach(() => {
	stubTheScreenSizeTheGridAsksFor();
	localStorage.clear();
});

/** What the list asked for, read without trusting how the owner is typed today. */
interface AskedOwner {
	kind: string;
	id: number;
	level?: number;
}

/** A Features service that answers only an upper unit of the given level and number, and fails for any other owner. */
const aServiceAnsweringOnlyUnitsOf = (
	answers: { level: number; id: number; answer: IFeatureList }[],
): IFeatureService => {
	const service = aFeatureServiceAnswering();
	service.getFeatureList = vi.fn((owner) => {
		const asked = owner as unknown as AskedOwner;
		const match = answers.find(
			(each) =>
				asked.kind === "upper" &&
				asked.level === each.level &&
				asked.id === each.id,
		);
		return match
			? Promise.resolve(match.answer)
			: Promise.reject(new Error("no such list"));
	});
	return service;
};

const unitNumbered = (id: number) =>
	Object.assign(new Portfolio(), { id, name: "My Initiatives", features: [] });

const aLevel = (
	level: number,
	unitSingular: string,
	unitPlural: string,
	itemSingular: string,
	itemPlural: string,
) => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular,
	itemPlural,
	unitCount: 1,
});

const theLevelsUpToAStrategy = [
	aLevel(1, "Team", "Teams", "Work Item", "Work Items"),
	aLevel(2, "Portfolio", "Portfolios", "Feature", "Features"),
	aLevel(3, "Strategy", "Strategies", "Initiative", "Initiatives"),
];

describe("The items tab of a unit above the Teams", () => {
	it("lists the unit's items and shows both notes on level 3", async () => {
		const service = aServiceAnsweringOnlyUnitsOf([
			{
				level: 3,
				id: 8,
				answer: {
					...aList([
						aRow(31, "NW-31", "Payments initiative"),
						aRow(32, "NW-32", "Search initiative"),
					]),
					heldElsewhere: [{ referenceId: "NW-90", holderName: "Borealis" }],
					withoutParent: 2,
				},
			},
		]);

		await renderAFeatureList(
			<UpperUnitFeatureList upperUnit={unitNumbered(8)} unitLevel={3} />,
			{ featureService: service, levels: theLevelsUpToAStrategy },
		);

		expect(
			await screen.findByText(/Payments initiative/),
			"The unit's own items must be listed on the items tab of a level-3 unit.",
		).toBeInTheDocument();
		expect(screen.getByText(/Search initiative/)).toBeInTheDocument();
		expect(
			screen.getByText(
				/1 Initiative your query returns belongs to another Strategy/,
			),
			"The note about items another unit holds must say how many, instead of failing to load.",
		).toBeInTheDocument();
		expect(screen.getByText(/NW-90 -> Borealis/)).toBeInTheDocument();
		expect(
			screen.getByText(/2 Initiatives have no parent on the next level/),
			"The note about items without a parent must show its count.",
		).toBeInTheDocument();
		expect(
			screen.queryByText(/couldn't be loaded|could not be loaded/),
			"A level-3 unit's items tab must show no failure look when its list can be read.",
		).not.toBeInTheDocument();
	});

	it("never shows the list of a level-2 unit for a level-3 unit with the same number", async () => {
		const service = aServiceAnsweringOnlyUnitsOf([
			{
				level: 2,
				id: 8,
				// A level sits above level 2, so its answer carries the count of items without a parent.
				answer: {
					...aList([aRow(41, "NW-41", "Level two item")]),
					heldElsewhere: [{ referenceId: "NW-91", holderName: "Atlas" }],
					withoutParent: 1,
				},
			},
			{
				level: 3,
				id: 8,
				answer: aList([aRow(51, "NW-51", "Level three item")]),
			},
		]);
		const page = await renderAFeatureList(
			<UpperUnitFeatureList upperUnit={unitNumbered(8)} unitLevel={2} />,
			{ featureService: service },
		);
		await screen.findByText(/Level two item/);
		expect(
			screen.getByText(/1 Feature your query returns belongs to another/),
			"The note about items another unit holds must show on a level-2 unit.",
		).toBeInTheDocument();
		expect(screen.getByText(/NW-91 -> Atlas/)).toBeInTheDocument();
		expect(
			screen.getByText(/1 Feature has no parent on the next level/),
			"The note about items without a parent must show on a level-2 unit that has a level above.",
		).toBeInTheDocument();

		page.rerender(
			<UpperUnitFeatureList upperUnit={unitNumbered(8)} unitLevel={3} />,
		);

		expect(
			screen.queryByText(/Level two item/),
			"Right after the move, the first unit's items must not stay shown as the new unit's items.",
		).not.toBeInTheDocument();
		expect(
			await screen.findByText(/Level three item/),
			"A unit on another level with the same number must show its own items, not the answer read for the first.",
		).toBeInTheDocument();
		expect(screen.queryByText(/Level two item/)).not.toBeInTheDocument();
	});
});
