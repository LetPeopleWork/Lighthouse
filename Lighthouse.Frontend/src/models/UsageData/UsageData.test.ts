import { describe, expect, it } from "vitest";
import { usageDataLevelPlaceOf } from "./UsageData";

describe("usageDataLevelPlaceOf", () => {
	it.each([2, 7, 100])(
		"reports a level on ordinal %i as that plain number",
		(ordinal) => {
			expect(usageDataLevelPlaceOf(ordinal)).toBe(ordinal);
		},
	);

	it.each([1, 0, -3, 2.5, 101])(
		"refuses ordinal %s, which is no level above the Teams an organization can have",
		(ordinal) => {
			expect(() => usageDataLevelPlaceOf(ordinal)).toThrow(
				new RangeError(
					`Only a level above the Teams, on a place from 2 to 100, has a place to report, but ordinal ${ordinal} was given. Report the place of the level that was added or removed.`,
				),
			);
		},
	);
});
