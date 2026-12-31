// biome-ignore-all lint/suspicious/noTemplateCurlyInString: the planted sources are code, written as plain strings.
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { describe, expect, it } from "vitest";
import { findUnitWordDrift, findUnitWords } from "./unitWordsRule";

const findingsIn = (source: string) =>
	findUnitWords("src/pages/Page.tsx", source);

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

describe("a term read through an object", () => {
	it.each([
		["a held Terminology", 'terminology.getTerm("team")'],
		["a fresh Terminology", 'useTerminology().getTerm("portfolio")'],
		["an optional Terminology", 'terminology?.getTerm("workItem")'],
	])("is found on %s", (_on, read) => {
		const findings = findingsIn(`const a = ${read};`);

		expect(findings.map((finding) => finding.kind)).toEqual(["term-read"]);
	});
});

describe("code that reads no unit or item term", () => {
	it.each([
		["another function given the word", 'find("team")'],
		["the same key of another object", "SIZES.TEAM"],
		["a key that is only put together", "getTerm(`team${kind}`)"],
	])("is let through: %s", (_what, code) => {
		expect(findingsIn(`const a = ${code};`)).toEqual([]);
	});
});

describe("a single unit word where a user reads it", () => {
	it.each([
		["put into the page", 'const a = <p>{"Teams"}</p>;'],
		["a template as a label", "const a = <Field label={`Teams`} />;"],
		["one choice of two", 'const a = <p>{many ? "Teams" : ""}</p>;'],
		["a stand-in for a name", 'const a = <Field title={name || "Teams"} />;'],
		["inside a fragment", "const a = <>Teams</>;"],
		["spread over lines", "const a = (\n\t<p>\n\t\tTeams\n\t</p>\n);"],
	])("is found when it is %s", (_how, source) => {
		expect(findingsIn(source)).toEqual([{ kind: "typed-word", text: "Teams" }]);
	});

	it("is not found where it only decides which text is shown", () => {
		const findings = findingsIn(
			'const a = <Field label={kind === "team" ? "One" : "Two"} />;',
		);

		expect(findings).toEqual([]);
	});

	it("is reported as one line with single spaces, as an allowed text is written", () => {
		const findings = findingsIn(
			"const a = (\n\t<p>\n\t\tAdd  a\n\t\tteam\n\t</p>\n);",
		);

		expect(findings).toEqual([{ kind: "typed-word", text: "Add a team" }]);
	});

	it("is found in what is made from a text that is no error", () => {
		const findings = findingsIn('const a = new Banner("Add a team");');

		expect(findings).toEqual([{ kind: "typed-word", text: "Add a team" }]);
	});
});

describe("a file that cannot be parsed", () => {
	it("is refused by its path, never taken for clean", () => {
		expect(() => findingsIn('const a = getTerm("team"')).toThrow(
			/could not read src\/pages\/Page\.tsx/,
		);
	});
});

describe("a text that may stay in a file", () => {
	it.each([
		["another typed word", 'export const other = "Add a team";'],
		["a term read", 'export const other = getTerm("team");'],
	])("does not let %s beside it through", (_what, beside) => {
		const root = mkdtempSync(join(tmpdir(), "unit-words-"));
		mkdirSync(join(root, "src"));
		writeFileSync(
			join(root, "src/Allowed.ts"),
			`export const hint = "Select Linear Team";\n${beside}`,
		);

		const drift = findUnitWordDrift(
			root,
			[],
			[{ path: "src/Allowed.ts", text: "Select Linear Team" }],
		);
		rmSync(root, { recursive: true, force: true });

		expect(drift.newcomers).toEqual(["src/Allowed.ts"]);
	});
});
