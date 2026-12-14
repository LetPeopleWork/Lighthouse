import { describe, expect, it } from "vitest";
import { UsageDataLevelPlace, usageDataLevelPlaceOf } from "./UsageData";

describe("usageDataLevelPlaceOf", () => {
	it.each([
		[2, UsageDataLevelPlace.Second],
		[3, UsageDataLevelPlace.Third],
		[4, UsageDataLevelPlace.Fourth],
		[5, UsageDataLevelPlace.FifthOrHigher],
		[9, UsageDataLevelPlace.FifthOrHigher],
	])("reports a level on ordinal %i as the %s place", (ordinal, place) => {
		expect(usageDataLevelPlaceOf(ordinal)).toBe(place);
	});

	it.each([1, 0, 2.5])(
		"refuses ordinal %s, which is no level above the Teams",
		(ordinal) => {
			expect(() => usageDataLevelPlaceOf(ordinal)).toThrow(
				new RangeError(
					`Only a level above the Teams has a place to report, but ordinal ${ordinal} was given. Report the place of the level that was added or removed.`,
				),
			);
		},
	);
});
