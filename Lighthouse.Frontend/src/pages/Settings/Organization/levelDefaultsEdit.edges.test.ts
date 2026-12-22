import { describe, expect, it } from "vitest";
import type { ParentSourceEntry } from "../../../models/Common/ParentSourceEntry";
import { rowsOfLevel, savedSeveralParentSources } from "./levelDefaultsEdit";

const field = (additionalFieldDefinitionId: number): ParentSourceEntry => ({
	kind: "AdditionalField",
	additionalFieldDefinitionId,
});
const ownParent: ParentSourceEntry = { kind: "TrackerParent" };

describe("rowsOfLevel, where little or nothing is set", () => {
	it("shows no row while the level's defaults are not known", () => {
		expect(rowsOfLevel(undefined, {})).toEqual([]);
	});

	it("shows the tracker's own parent and None where nothing is set, and names a field the connection lost by its id", () => {
		const rows = rowsOfLevel(
			{
				parentSources: null,
				estimation: null,
				sizeEstimateField: null,
				dependencyField: 99,
			},
			{},
		);

		expect(rows.map((row) => row.value)).toEqual([
			"Parent",
			"None",
			"None",
			"Unknown field (id 99)",
		]);
	});

	it("shows an estimation without a field as None and one without a unit by its field alone", () => {
		const shownFor = (additionalFieldDefinitionId: number | null) =>
			rowsOfLevel(
				{
					estimation: {
						additionalFieldDefinitionId,
						unit: additionalFieldDefinitionId === null ? "points" : null,
						useNonNumericEstimation: false,
						estimationCategoryValues: [],
					},
				},
				{ 12: "Story Points" },
			)[0].value;

		expect(shownFor(null)).toBe("None");
		expect(shownFor(12)).toBe("Story Points");
	});
});

describe("savedSeveralParentSources, comparing with what the level held", () => {
	it.each([
		{ held: "nothing yet", stored: undefined, sent: [ownParent, field(11)] },
		{
			held: "the same sources in another order",
			stored: { parentSources: [field(11), ownParent] },
			sent: [ownParent, field(11)],
		},
		{
			held: "another field in the same place",
			stored: { parentSources: [ownParent, field(11)] },
			sent: [ownParent, field(12)],
		},
	])(
		"counts a list of several where the level held $held",
		({ stored, sent }) => {
			expect(savedSeveralParentSources(stored, { parentSources: sent })).toBe(
				true,
			);
		},
	);
});
