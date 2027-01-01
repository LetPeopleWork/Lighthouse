import { describe, expect, it } from "vitest";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import { fieldsChangedSince, whyUpdate } from "./whatASaveAsks";

const storyPoints: IAdditionalFieldDefinition = {
	id: 11,
	displayName: "Story Points",
	reference: "customfield_10016",
};
const fixVersions: IAdditionalFieldDefinition = {
	id: 12,
	displayName: "Fix Versions",
	reference: "fixVersions",
};

describe("fieldsChangedSince", () => {
	it.each([
		["nothing changed", [storyPoints, fixVersions], [storyPoints, fixVersions]],
		["no fields on either side", [], []],
		[
			"the same fields in another order",
			[storyPoints, fixVersions],
			[fixVersions, storyPoints],
		],
	])("%s is no change", (_, loaded, current) => {
		expect(fieldsChangedSince(loaded, current)).toBe(false);
	});

	it.each([
		["a field added", [storyPoints], [storyPoints, fixVersions]],
		["a field removed", [storyPoints, fixVersions], [storyPoints]],
		[
			"a field renamed",
			[storyPoints],
			[{ ...storyPoints, displayName: "Points" }],
		],
		[
			"a field pointed at another reference",
			[storyPoints],
			[{ ...storyPoints, reference: "customfield_99999" }],
		],
		[
			"a field back under a new id with the same name and reference",
			[storyPoints],
			[{ ...storyPoints, id: 99 }],
		],
		[
			"the names and references of two fields swapped",
			[storyPoints, fixVersions],
			[
				{
					...storyPoints,
					displayName: "Fix Versions",
					reference: "fixVersions",
				},
				{
					...fixVersions,
					displayName: "Story Points",
					reference: "customfield_10016",
				},
			],
		],
	])("%s is a change", (_, loaded, current) => {
		expect(fieldsChangedSince(loaded, current)).toBe(true);
	});
});

describe("whyUpdate", () => {
	const threeLevels = [
		{ level: 1, unitCount: 4 },
		{ level: 2, unitCount: 2 },
		{ level: 3, unitCount: 1 },
	];

	it.each([
		["on three levels", threeLevels],
		["on the highest level only", [{ level: 3, unitCount: 1 }]],
	])(
		"changed Additional Fields ask about everyone on a connection used %s",
		(_, levels) => {
			expect(whyUpdate(true, { levels })).toEqual({
				because: "fields",
				perLevel: levels,
			});
		},
	);

	it("changed Additional Fields ask nothing on a connection no unit uses", () => {
		expect(whyUpdate(true, { levels: [] })).toBeNull();
	});

	it("unchanged Additional Fields ask nothing", () => {
		expect(whyUpdate(false, { levels: threeLevels })).toBeNull();
	});
});
