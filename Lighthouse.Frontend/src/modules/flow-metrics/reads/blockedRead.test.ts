import { describe, expect, it } from "vitest";
import { blockedCountsRead } from "./blockedRead";

describe("The blocked counts of a range", () => {
	it("are asked from the day before it, also across a month, so the trend has something to compare with", () => {
		const { queryKey } = blockedCountsRead.live(
			{ level: 1, number: 7, updatedAt: 1 },
			{ from: "2026-03-01", to: "2026-03-09" },
		);

		expect(queryKey.at(-1)).toMatchObject({
			from: "2026-02-28",
			to: "2026-03-09",
		});
	});
});
