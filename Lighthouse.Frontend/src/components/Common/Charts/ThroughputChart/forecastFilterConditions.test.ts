import { describe, expect, it } from "vitest";
import { parseForecastFilterConditions } from "./forecastFilterConditions";

describe("The conditions of a stored forecast filter", () => {
	it("are the ones it names", () => {
		const stored = JSON.stringify({
			conditions: [{ fieldKey: "workitem.type" }],
		});

		expect(parseForecastFilterConditions(stored)).toEqual([
			{ fieldKey: "workitem.type" },
		]);
	});

	it.each([
		["is missing", undefined],
		["is null", null],
		["is empty", ""],
		["is blank", "   "],
		["names no conditions", "{}"],
		["cannot be read", "{broken"],
	])("are none when what is stored %s", (_what, stored) => {
		expect(parseForecastFilterConditions(stored)).toEqual([]);
	});
});
