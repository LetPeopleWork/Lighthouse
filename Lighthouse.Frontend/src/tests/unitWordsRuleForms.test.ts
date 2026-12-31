// biome-ignore-all lint/suspicious/noTemplateCurlyInString: the planted sources are code, written as plain strings.
import { describe, expect, it } from "vitest";
import { findUnitWords } from "./unitWordsRule";

describe("a term read in a less usual form", () => {
	// A Feature read, because nothing else in such a file would make the rule look at it.
	it.each([
		["a template for the term's name", "getTerm(`feature`)"],
		["a template for the key", "getTerm(TERMINOLOGY_KEYS[`FEATURE`])"],
		["an optional call", 'getTerm?.("feature")'],
		["an optional chain to the key", "read(TERMINOLOGY_KEYS?.FEATURE)"],
		["an optional chain to the index", 'read(TERMINOLOGY_KEYS?.["FEATURE"])'],
	])("is found through %s", (_form, read) => {
		const findings = findUnitWords("src/pages/Page.ts", `const a = ${read};`);

		expect(findings.map((finding) => finding.kind)).toEqual(["term-read"]);
	});
});
