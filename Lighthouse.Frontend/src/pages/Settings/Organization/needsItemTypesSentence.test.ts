import { describe, expect, it } from "vitest";
import { needsItemTypesSentence } from "./needsItemTypesSentence";

describe("the line of a unit that reads no types", () => {
	it("names the unit's connection in brackets", () => {
		expect(
			needsItemTypesSentence(
				{ unitName: "Roadmap Crew", connectionName: "Jira" },
				"Ticket",
			),
		).toBe(
			"Roadmap Crew (Jira) reads no Ticket types and is not refreshed until one is ticked.",
		);
	});

	it("leaves the brackets out when the unit's connection no longer exists", () => {
		expect(
			needsItemTypesSentence(
				{ unitName: "Roadmap Crew", connectionName: null },
				"Work Item",
			),
		).toBe(
			"Roadmap Crew reads no Work Item types and is not refreshed until one is ticked.",
		);
	});
});
