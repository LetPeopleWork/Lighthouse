import { describe, expect, it } from "vitest";
import { filterChoiceOf } from "./filterChoice";

describe("The filter choice asked for", () => {
	it.each([
		[undefined, "AS_CONFIGURED"],
		[true, "ON"],
		[false, "OFF"],
	])("for %s is %s", (applyFilter, choice) => {
		expect(filterChoiceOf(applyFilter)).toBe(choice);
	});
});
