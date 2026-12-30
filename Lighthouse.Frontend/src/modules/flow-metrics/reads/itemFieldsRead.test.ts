import { describe, expect, it } from "vitest";
import { itemFieldsStateOf } from "./itemFieldsRead";

describe("The names of the additional fields", () => {
	it.each([
		["while they are on their way", "ready", false, false, true, false],
		["once they are there", "ready", true, false, false, false],
		["when they could not be read", "ready", false, true, false, true],
		["when the unit could not be read", "error", false, false, false, true],
	] as const)("%s", (_when, unit, hasAnswer, isError, isPending, isFailed) => {
		expect(itemFieldsStateOf(true, unit, hasAnswer, isError)).toEqual({
			isPending,
			isFailed,
		});
	});
});
