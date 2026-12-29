import { describe, expect, it } from "vitest";
import type { ReportNotesInPdf } from "../../models/Report";
import {
	choiceWhenIncluded,
	choiceWhenNamed,
	requestWithNotes,
	type WithoutNotesInPdf,
} from "./notesInPdf";

describe("the choice for the notes in the PDF", () => {
	const content: WithoutNotesInPdf<{ name: string }> = {
		name: "Engagement start",
	};

	it("is not sent while nobody touched it", () => {
		expect(requestWithNotes(content, null)).not.toHaveProperty("notesInPdf");
	});

	it.each<[string, ReportNotesInPdf, ReportNotesInPdf]>([
		["included", choiceWhenIncluded(true), "WITH_NAMES"],
		["left out", choiceWhenIncluded(false), "NONE"],
		["named", choiceWhenNamed(true), "WITH_NAMES"],
		["unnamed", choiceWhenNamed(false), "WITHOUT_NAMES"],
	])("is sent beside the rest once the notes are %s", (_, choice, expected) => {
		expect(requestWithNotes(content, choice)).toEqual({
			name: "Engagement start",
			notesInPdf: expected,
		});
	});
});
