import { describe, expect, it } from "vitest";
import offered from "../../samples/report-charts.json";
import { chartNamesOn } from "./reportCharts";

/** The server is held to the same file, so neither side can offer a chart the other does not know. */
const inOneOrder = (names: readonly string[]) =>
	[...names].sort((one, other) => one.localeCompare(other));

describe("the charts a report can draw", () => {
	it.each(["leaf", "upper"] as const)(
		"are exactly those the server offers a unit on the %s side of the structure",
		(role) => {
			expect(inOneOrder(chartNamesOn(role))).toEqual(inOneOrder(offered[role]));
		},
	);
});
