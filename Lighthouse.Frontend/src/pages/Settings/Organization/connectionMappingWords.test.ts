import { describe, expect, it } from "vitest";
import { alreadyOnThisLevelLine } from "./connectionMappingWords";

describe("alreadyOnThisLevelLine", () => {
	it("names the type as the level spells it", () => {
		expect(alreadyOnThisLevelLine("Story")).toBe(
			"Story is already on this level.",
		);
	});
});
