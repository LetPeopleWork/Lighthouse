import { describe, expect, it } from "vitest";
import { heldElsewhereSentence, withoutParentSentence } from "./levelNoteWords";

const words = { item: "Change", items: "Changes", unit: "Tribe" };

describe("the sentences of the notes on an upper unit's page", () => {
	it.each([
		[1, "1 Change has no parent on the next level up."],
		[2, "2 Changes have no parent on the next level up."],
	])("say that %i of the items without a parent", (count, sentence) => {
		expect(withoutParentSentence(count, words)).toBe(sentence);
	});

	it.each([
		[1, "1 Change your query returns belongs to another Tribe."],
		[2, "2 Changes your query returns belong to another Tribe."],
	])("say that %i of the items another unit holds", (count, sentence) => {
		expect(heldElsewhereSentence(count, words)).toBe(sentence);
	});
});
