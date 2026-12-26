import { describe, expect, it } from "vitest";
import { CANNOT_BE_REBUILT, rebuildWarningOf } from "./thenRebuildCopy";

describe("The warning before a report is deleted", () => {
	it.each([
		["can no longer be rebuilt", { thenRebuildable: false }, CANNOT_BE_REBUILT],
		["can still be rebuilt", { thenRebuildable: true }, undefined],
		["is of a type this version cannot show", undefined, undefined],
	])("fits a Then that %s", (_, thenAndNow, warning) => {
		expect(rebuildWarningOf({ thenAndNow })).toBe(warning);
	});
});
