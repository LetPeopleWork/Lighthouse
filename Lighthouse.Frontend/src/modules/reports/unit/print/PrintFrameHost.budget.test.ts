import { describe, expect, it } from "vitest";
import { timeAFrameIsGivenMs } from "./timeAFrameIsGiven";

describe("the time a print frame is given", () => {
	it.each([
		[1, 0, 30_000],
		[2, 0, 32_000],
		[50, 0, 128_000],
		[1, 23, 53_000],
		[2, 5, 37_000],
	])(
		"for %i reports with %i sections is %i ms: 30 s, 2 s for each report beyond the first and 1 s for each section",
		(reports, sections, ms) => {
			expect(timeAFrameIsGivenMs(reports, sections)).toBe(ms);
		},
	);
});
