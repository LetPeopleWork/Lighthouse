import { describe, expect, it } from "vitest";
import { parseForecastFilterConditions } from "./forecastFilterConditions";

describe("The conditions of a stored forecast filter", () => {
	it.each([
		["names no conditions", "{}"],
		["cannot be read", "{broken"],
	])("are none when what is stored %s", (_what, stored) => {
		expect(parseForecastFilterConditions(stored)).toEqual([]);
	});
});
