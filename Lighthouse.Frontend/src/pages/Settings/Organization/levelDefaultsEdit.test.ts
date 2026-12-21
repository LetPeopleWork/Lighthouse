import { describe, expect, it } from "vitest";
import type { ILevelDefaults } from "../../../models/Mapping/ConnectionMapping";
import { rowsOfLevel, savedSeveralParentSources } from "./levelDefaultsEdit";

const fieldNames: Record<number, string> = {
	11: "Epic Link",
	12: "Story Points",
	13: "Size",
	14: "Owner",
	15: "Depends on",
};

const theLevelRightAboveTheTeams: ILevelDefaults = {
	parentSources: [
		{ kind: "TrackerParent" },
		{ kind: "AdditionalField", additionalFieldDefinitionId: 11 },
	],
	estimation: {
		additionalFieldDefinitionId: 12,
		unit: "points",
		useNonNumericEstimation: false,
		estimationCategoryValues: [],
	},
	dependencyField: 15,
	sizeEstimateField: 13,
	featureOwnerField: 14,
};

describe("rowsOfLevel", () => {
	it("shows a row for every setting the level holds, in the order of the Connection mapping tab, each value named by its field", () => {
		const rows = rowsOfLevel(theLevelRightAboveTheTeams, fieldNames);

		expect(rows.map((row) => row.setting)).toEqual([
			"Parent sources",
			"Estimation",
			"Size Estimate",
			"Feature Owner",
			"Dependency",
		]);
		expect(rows[0].value).toBe("Parent, Epic Link");
		expect(rows[1].value).toBe("Story Points (points)");
		expect(rows.slice(2).map((row) => row.value)).toEqual([
			"Size",
			"Owner",
			"Depends on",
		]);
	});

	it("shows no row for a setting the level does not hold, and a row for a held one that is not set", () => {
		const rows = rowsOfLevel(
			{ parentSources: null, estimation: null },
			fieldNames,
		);

		expect(rows.map((row) => row.setting)).toEqual([
			"Parent sources",
			"Estimation",
		]);
	});
});

describe("savedSeveralParentSources", () => {
	const twoSources = {
		parentSources: theLevelRightAboveTheTeams.parentSources,
	};
	const oneSource = { parentSources: [{ kind: "TrackerParent" as const }] };

	it("counts a save that now lists several parent sources where the level listed fewer or other ones", () => {
		expect(savedSeveralParentSources(oneSource, twoSources)).toBe(true);
	});

	it("does not count a save that lists one source, or that sends the same several sources again, or sends no list", () => {
		expect(savedSeveralParentSources(twoSources, oneSource)).toBe(false);
		expect(savedSeveralParentSources(twoSources, twoSources)).toBe(false);
		expect(
			savedSeveralParentSources(oneSource, { featureOwnerField: 14 }),
		).toBe(false);
	});
});
