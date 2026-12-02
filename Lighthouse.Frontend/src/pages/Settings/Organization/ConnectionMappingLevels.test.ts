import { describe, expect, it } from "vitest";
import type { IConnectionMapping } from "../../../models/Mapping/ConnectionMapping";
import { typesOnBothLevels } from "./ConnectionMappingLevels";

describe("typesOnBothLevels", () => {
	it("lists each type both levels list once, in the spelling of the first level, and no other type", () => {
		const mapping: IConnectionMapping = {
			connectionId: 1,
			usesItemTypes: true,
			version: "v-1",
			levels: [
				{
					level: "Team",
					unitCount: 2,
					types: [
						{ name: "Story", onBothLevels: true },
						{ name: "Bug", onBothLevels: false },
					],
				},
				{
					level: "Portfolio",
					unitCount: 1,
					types: [
						{ name: "Epic", onBothLevels: false },
						{ name: "story", onBothLevels: true },
					],
				},
			],
		};

		expect(typesOnBothLevels(mapping)).toEqual(["Story"]);
	});
});
