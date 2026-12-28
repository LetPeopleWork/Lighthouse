import { describe, expect, it } from "vitest";
import { extractWorkItems } from "./workItemLookup";

describe("extractWorkItems", () => {
	it("holds no Work Items when there is nothing to extract from", () => {
		expect(extractWorkItems(undefined)).toEqual([]);
	});
});
