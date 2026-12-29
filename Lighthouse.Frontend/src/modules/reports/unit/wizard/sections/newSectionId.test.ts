import { describe, expect, it } from "vitest";
import { newSectionId } from "./newSectionId";

describe("the id of a section that is not saved yet", () => {
	it.each<[string, string[], string]>([
		["starts at one", [], "new-1"],
		["does not count saved sections", ["41", "renew-7", "new-7b"], "new-1"],
		[
			"is one above the highest, also when lower ones were removed",
			["new-10", "41", "new-9"],
			"new-11",
		],
	])("%s", (_, ids, expected) => {
		expect(newSectionId(ids)).toBe(expected);
	});
});
