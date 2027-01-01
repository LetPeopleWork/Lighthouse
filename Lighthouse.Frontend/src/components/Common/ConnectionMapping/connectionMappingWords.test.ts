import { describe, expect, it } from "vitest";
import {
	alreadyOnThisLevelLine,
	nothingToMapLine,
} from "./connectionMappingWords";

describe("alreadyOnThisLevelLine", () => {
	it("names the type as the level spells it", () => {
		expect(alreadyOnThisLevelLine("Story")).toBe(
			"Story is already on this level.",
		);
	});
});

describe("nothingToMapLine", () => {
	it("names the tracker as a person writes it", () => {
		expect(nothingToMapLine("KanbanAsCode")).toBe(
			"Kanban as Code (Folder or git) does not use types; nothing to map.",
		);
	});
});
