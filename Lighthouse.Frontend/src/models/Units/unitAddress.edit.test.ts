import { describe, expect, it } from "vitest";
import { addressOfOldLink } from "./unitAddress";

describe("addressOfOldLink", () => {
	it("keeps an old edit link that names no unit as the page of that name instead of inventing a settings address", () => {
		expect(addressOfOldLink(1, "edit")).toBe("/levels/1/units/edit");
	});
});
