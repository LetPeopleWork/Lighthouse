// biome-ignore-all lint/suspicious/noTemplateCurlyInString: the planted sources are code with template literals, written as plain strings.
import { parseSync } from "vite";
import { describe, expect, it } from "vitest";

/** What the rule says about one breach: how the word got there, and the text as a reader of the code sees it. */
interface UnitWordFinding {
	readonly kind: "term-read" | "typed-word";
	readonly text: string;
}

interface UnitWordsRule {
	/** `path` is the file's path from the frontend root; `allowedTexts` are exact texts that may stay. */
	findUnitWords(
		path: string,
		source: string,
		allowedTexts?: readonly string[],
	): readonly UnitWordFinding[];
}

const ruleModule = "./unitWordsRule.ts";

const loadRule = async (): Promise<UnitWordsRule | null> => {
	try {
		return await import(/* @vite-ignore */ ruleModule);
	} catch {
		return null;
	}
};

const A_PAGE = "src/pages/Some/Page.tsx";

const findingsIn = async (
	source: string,
	path: string = A_PAGE,
	allowedTexts?: readonly string[],
): Promise<readonly UnitWordFinding[]> => {
	expect(
		parseSync(path, source).errors,
		"the planted source must parse",
	).toEqual([]);

	const rule = await loadRule();
	expect(
		rule,
		"src/tests/unitWordsRule.ts must export findUnitWords(path, source, allowedTexts?)",
	).not.toBeNull();

	return (rule as UnitWordsRule).findUnitWords(path, source, allowedTexts);
};

const kindsOf = (findings: readonly UnitWordFinding[]) =>
	findings.map((finding) => finding.kind);

const typed = (text: string): UnitWordFinding => ({ kind: "typed-word", text });

describe("a unit or item term read directly", () => {
	it.each([
		"TEAM",
		"TEAMS",
		"PORTFOLIO",
		"PORTFOLIOS",
		"WORK_ITEM",
		"WORK_ITEMS",
		"FEATURE",
		"FEATURES",
	])("is found for %s", async (key) => {
		const findings = await findingsIn(
			`const word = getTerm(TERMINOLOGY_KEYS.${key});`,
		);

		expect(kindsOf(findings)).toEqual(["term-read"]);
	});

	it.each([
		["by index", 'const word = getTerm(TERMINOLOGY_KEYS["TEAM"]);'],
		["by the term's own name", 'const word = getTerm("portfolios");'],
		["by a name of two words", 'const word = getTerm("workItems");'],
	])("is found when it is read %s", async (_how, source) => {
		expect(kindsOf(await findingsIn(source))).toEqual(["term-read"]);
	});

	it("is not found for a term that names no unit and no item", async () => {
		const findings = await findingsIn(
			'const words = [getTerm(TERMINOLOGY_KEYS.DELIVERY), getTerm("cycleTime")];',
		);

		expect(findings).toEqual([]);
	});
});

describe("a unit word typed into a text", () => {
	it.each([
		["a string", 'show("Add Team to a list");', "Add Team to a list"],
		[
			"a string in small letters",
			'const hint = "you have no portfolios";',
			"you have no portfolios",
		],
		[
			"a string in capitals",
			'const hint = "Every TEAM here";',
			"Every TEAM here",
		],
		["text on the page", "const a = <p>No Team yet</p>;", "No Team yet"],
		["a single word on the page", "const a = <th>Teams</th>;", "Teams"],
		[
			"a single word as a property a reader sees",
			'const column = { headerName: "Portfolio" };',
			"Portfolio",
		],
	])("is found in %s", async (_where, source, text) => {
		expect(await findingsIn(source)).toEqual([typed(text)]);
	});

	it.each([
		"label",
		"title",
		"aria-label",
		"placeholder",
		"headerName",
		"description",
		"premiumExtraInfo",
		"defaultTooltip",
	])("is found when a single word is given as %s", async (name) => {
		const findings = await findingsIn(`const a = <Field ${name}="Team" />;`);

		expect(findings).toEqual([typed("Team")]);
	});

	it("is found in the text around a value put into a sentence", async () => {
		const findings = await findingsIn(
			"const question = `Update ${count} teams now?`;",
		);

		expect(kindsOf(findings)).toEqual(["typed-word"]);
	});
});

describe("code that only looks like a unit word to a reader", () => {
	it.each([
		[
			"comments",
			'// Add a Team here\n/* "every portfolio" */\nconst a = <p>{/* no team */}</p>;',
		],
		["names in the code", "const a = <TeamList teams={portfolio.teams} />;"],
		[
			"where a module is found",
			'import a from "./my team/list";\nexport * from "./every portfolio";',
		],
		[
			"what goes to the console",
			'console.log("no team found");\nconsole.error(`portfolio ${id} failed to load`);',
		],
		["what an error says", 'throw new Error("No portfolio was found");'],
		[
			"single words no reader sees",
			'const key = ["teams"];\nconst isOne = kind === "Portfolio";\nconst to = "/teams/new";\nconst id = `team-${n}`;',
		],
		["longer words that contain one", 'const a = "A steamy teammate";'],
	])("is let through: %s", async (_what, source) => {
		expect(await findingsIn(source)).toEqual([]);
	});

	it("lets a text that may stay through and still finds the one beside it", async () => {
		const findings = await findingsIn(
			'const a = <><Field label="Select Linear Team" /><p>Add a team</p></>;',
			A_PAGE,
			["Select Linear Team"],
		);

		expect(findings).toEqual([typed("Add a team")]);
	});

	it("does not let a longer text through because a part of it may stay", async () => {
		const findings = await findingsIn(
			'const a = <Field label="Select Linear Team" />;',
			A_PAGE,
			["Linear Team"],
		);

		expect(findings).toEqual([typed("Select Linear Team")]);
	});
});

describe("a file that may read the terms and type the words", () => {
	it.each([
		"src/models/Levels/wordsOfLevel.ts",
		"src/hooks/useWords.ts",
		"src/hooks/ItemSizeWord.ts",
		"src/models/TerminologyKeys.ts",
		"src/services/TerminologyContext.tsx",
		"src/modules/flow-metrics/dashboard/WordsOfUnit.tsx",
		"src/pages/Some/Page.test.tsx",
		"src/pages/Some/PageTestKit.tsx",
		"src/pages/Some/PageFixture.ts",
		"src/tests/helpers.ts",
		"src/generated/graphql.ts",
	])("is left alone: %s", async (path) => {
		const findings = await findingsIn(
			'export const words = [getTerm("team"), "Add a team"];',
			path,
		);

		expect(findings).toEqual([]);
	});
});
