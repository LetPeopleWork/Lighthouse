import { describe, expect, it } from "vitest";
import { placeOfLevel } from "../Levels/Level";
import {
	fillsLevel,
	noConnectionCanFillSentence,
	trackersFillingEveryLevel,
} from "./levelReach";
import type {
	IWorkTrackingSystemConnection,
	WorkTrackingSystemType,
} from "./WorkTrackingSystemConnection";

const connection = (
	workTrackingSystem: WorkTrackingSystemType,
	highestFillablePlace?: number,
): IWorkTrackingSystemConnection =>
	({
		workTrackingSystem,
		highestFillablePlace,
	}) as IWorkTrackingSystemConnection;

const wordOfPlace = (place: number): string =>
	({ 1: "Team", 2: "Portfolio", 3: "Programme" })[place] ?? "?";

describe("noConnectionCanFillSentence", () => {
	it("names each limited tracker by its reach, the lowest reach first, and leaves out trackers that fill every level", () => {
		const sentence = noConnectionCanFillSentence(
			[
				connection("AzureDevOps", 2),
				connection("Jira"),
				connection("Linear", 1),
			],
			"Programme",
			wordOfPlace,
			["Jira", "Csv"],
		);

		expect(sentence).toBe(
			"No connection can fill the Programme level. Of your trackers, Linear fills only the Team level and Azure DevOps up to the Portfolio level. Add a Jira or CSV connection under Settings > Connections.",
		);
	});

	it("says nothing about reach when no configured tracker is limited, and asks for a connection when no tracker is known", () => {
		const sentence = noConnectionCanFillSentence(
			[connection("Jira")],
			"Programme",
			wordOfPlace,
			undefined,
		);

		expect(sentence).toBe(
			"No connection can fill the Programme level. Add a connection under Settings > Connections.",
		);
	});

	it("joins three trackers to add with commas and a last or", () => {
		const sentence = noConnectionCanFillSentence([], "Programme", wordOfPlace, [
			"Jira",
			"Linear",
			"ServiceNow",
		]);

		expect(sentence).toBe(
			"No connection can fill the Programme level. Add a Jira, Linear or ServiceNow connection under Settings > Connections.",
		);
	});

	it("names a single tracker to add without a joiner", () => {
		const sentence = noConnectionCanFillSentence([], "Programme", wordOfPlace, [
			"Linear",
		]);

		expect(sentence).toContain("Add a Linear connection");
	});
});

describe("fillsLevel and trackersFillingEveryLevel", () => {
	it("fills a place up to its highest place, and every place when it names none", () => {
		expect(fillsLevel(connection("Linear", 2), 2)).toBe(true);
		expect(fillsLevel(connection("Linear", 2), 3)).toBe(false);
		expect(fillsLevel(connection("Jira"), 9)).toBe(true);
	});

	it("keeps the supported trackers that name no highest place", () => {
		expect(
			trackersFillingEveryLevel([
				connection("Jira"),
				connection("Linear", 2),
				connection("AzureDevOps"),
			]),
		).toEqual(["Jira", "AzureDevOps"]);
	});
});

describe("placeOfLevel", () => {
	it("is the ordinal of the level with the id, and undefined for an id the structure does not hold", () => {
		const levels = [
			{
				level: 5,
				ordinal: 2,
				unitSingular: "Portfolio",
				unitPlural: "Portfolios",
				itemSingular: "Feature",
				itemPlural: "Features",
			},
		];

		expect(placeOfLevel(levels, 5)).toBe(2);
		expect(placeOfLevel(levels, 9)).toBeUndefined();
	});
});
