import { describe, expect, it } from "vitest";
import { listItemAcrossOf } from "./reportAnswers";

describe("a report in the list across units", () => {
	it("is refused when its unit has no name, rather than shown without one", () => {
		const unnamed = {
			id: 4,
			name: "Engagement start",
			templateKey: "then-and-now",
			createdOn: "2026-10-02",
			thenRebuildable: true,
			level: 1,
			number: 7,
			unitName: null,
		};

		expect(() => listItemAcrossOf(unnamed)).toThrow(
			"Received an unexpected response from the server.",
		);
	});
});
