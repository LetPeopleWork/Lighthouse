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
	it.each([
		[{ teams: 4, portfolios: 2 }],
		[{ teams: 3, portfolios: 0 }],
		[{ teams: 0, portfolios: 2 }],
	])(
		"changed Additional Fields ask about everyone on a connection used by %j",
		(usage) => {
			expect(whyUpdate(true, usage)).toEqual({ because: "fields", ...usage });
		},
	);

	it("changed Additional Fields ask nothing on a connection no Team or Portfolio uses", () => {
		expect(whyUpdate(true, { teams: 0, portfolios: 0 })).toBeNull();
	});

	it("unchanged Additional Fields ask nothing", () => {
		expect(whyUpdate(false, { teams: 4, portfolios: 2 })).toBeNull();
	});
});
