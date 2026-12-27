import { describe, expect, it } from "vitest";
import { chartUnitOf } from "./chartUnit";

describe("The unit a chart is drawn for", () => {
	it("is told apart by level, number and its last update, and carries what the charts show of it", () => {
		const entity = { id: 7, lastUpdated: new Date(5), systemWIPLimit: 4 };

		const unit = chartUnitOf(entity, 3, {
			itemsWord: "Stories",
			hasThroughputFilter: true,
		});

		expect(unit).toEqual({
			level: 3,
			number: 7,
			updatedAt: 5,
			itemsWord: "Stories",
			hasThroughputFilter: true,
			wipLimit: 4,
			sle: null,
		});
	});
});
