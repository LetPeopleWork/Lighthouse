// biome-ignore-all lint/suspicious/noTemplateCurlyInString: the planted sources are code with template literals, written as plain strings.
import {
	chmodSync,
	mkdirSync,
	mkdtempSync,
	rmSync,
	writeFileSync,
} from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { parseSync } from "vite";
import { afterEach, describe, expect, it } from "vitest";

/** What the rule says about one breach: how the word got there, and the text as a reader of the code sees it. */
interface UnitWordFinding {
	readonly kind: "term-read" | "typed-word";
	readonly text: string;
}

/** One exact text that may stay, in one file only. */
interface AllowedText {
	readonly path: string;
	readonly text: string;
}

/** How a tree differs from what is listed and allowed; every entry is a path from the frontend root. */
interface UnitWordDrift {
	/** Files that break the rule and are not listed. */
	readonly newcomers: readonly string[];
	/** Listed files that are clean or gone. */
	readonly stale: readonly string[];
	/** Allowed texts that no longer keep anything, as "path: text". */
	readonly staleAllowed: readonly string[];
}

interface UnitWordsRule {
	/** Reads every code file under `root`/src and throws when a part of the tree cannot be read. */
	findUnitWordDrift(
		root: string,
		listed: readonly string[],
		allowed?: readonly AllowedText[],
	): UnitWordDrift;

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

const theRule = async (): Promise<UnitWordsRule> => {
	const rule = await loadRule();
	expect(
		rule,
		"src/tests/unitWordsRule.ts must export findUnitWords(path, source, allowedTexts?) and findUnitWordDrift(root, listed, allowed?)",
	).not.toBeNull();

	return rule as UnitWordsRule;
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

	return (await theRule()).findUnitWords(path, source, allowedTexts);
};

const kindsOf = (findings: readonly UnitWordFinding[]) =>
	findings.map((finding) => finding.kind);

const typed = (text: string): UnitWordFinding => ({ kind: "typed-word", text });

describe("a unit or item term read directly", () => {
	it.each([
		["Team", "TEAM"],
		["Teams", "TEAMS"],
		["Portfolio", "PORTFOLIO"],
		["Portfolios", "PORTFOLIOS"],
		["Work Item", "WORK_ITEM"],
		["Work Items", "WORK_ITEMS"],
		["Feature", "FEATURE"],
		["Features", "FEATURES"],
	])("is found for the term for %s", async (_word, key) => {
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
		["the rules for the words", "src/models/Levels/wordsOfLevel.ts"],
		["the hook that hands out the words", "src/hooks/useWords.ts"],
		["the words for sizes", "src/hooks/ItemSizeWord.ts"],
		["the names of the terms", "src/models/TerminologyKeys.ts"],
		["the reader of the Terminology", "src/services/TerminologyContext.tsx"],
		[
			"the words of a unit on the dashboard",
			"src/modules/flow-metrics/dashboard/WordsOfUnit.tsx",
		],
		["a test file", "src/pages/Some/Page.test.tsx"],
		["a test kit", "src/pages/Some/PageTestKit.tsx"],
		["a fixture", "src/pages/Some/PageFixture.ts"],
		["a shared test helper", "src/tests/helpers.ts"],
		["generated code", "src/generated/graphql.ts"],
	])("is left alone: %s", async (_kind, path) => {
		const findings = await findingsIn(
			'export const words = [getTerm("team"), "Add a team"];',
			path,
		);

		expect(findings).toEqual([]);
	});
});

const trees: string[] = [];
const lockedFolders: string[] = [];

/** Writes a small project to a throwaway folder, removed after each test. */
const projectWith = (files: Record<string, string>): string => {
	const root = mkdtempSync(join(tmpdir(), "unit-words-"));
	trees.push(root);

	for (const [path, content] of Object.entries(files)) {
		mkdirSync(dirname(join(root, path)), { recursive: true });
		writeFileSync(join(root, path), content);
	}

	return root;
};

const TYPES_A_WORD = 'export const hint = "Add a team";';
const IS_CLEAN = 'export const hint = "Add one";';
const NAMES_A_TRACKERS_TEAM = 'export const hint = "Select Linear Team";';

// A file that breaks the rule in every project below, so that a scan which finds nothing fails.
const CONTROL = "src/Control.ts";

const driftOf = async (
	files: Record<string, string>,
	listed: readonly string[] = [],
	allowed?: readonly AllowedText[],
): Promise<UnitWordDrift> => {
	const root = projectWith({ [CONTROL]: TYPES_A_WORD, ...files });

	return (await theRule()).findUnitWordDrift(root, listed, allowed);
};

const drift = (expected: Partial<UnitWordDrift>): UnitWordDrift => ({
	newcomers: [],
	stale: [],
	staleAllowed: [],
	...expected,
});

describe("the files of a whole project", () => {
	afterEach(() => {
		for (const folder of lockedFolders.splice(0)) {
			chmodSync(folder, 0o700);
		}
		for (const root of trees.splice(0)) {
			rmSync(root, { recursive: true, force: true });
		}
	});

	it("include code in a nested folder, which is new when it is not listed, and no other kind of file", async () => {
		const found = await driftOf({
			"src/pages/Some/Deep.tsx": "export const a = <p>No Team yet</p>;",
			"src/pages/Some/Deep.css": '.team::after { content: "Add a team"; }',
			"src/pages/Some/sample.json": '{ "hint": "Add a team" }',
		});

		expect(found).toEqual(
			drift({ newcomers: [CONTROL, "src/pages/Some/Deep.tsx"] }),
		);
	});

	it("may wait on the list while they still break the rule", async () => {
		const found = await driftOf({ "src/Listed.ts": TYPES_A_WORD }, [
			"src/Listed.ts",
		]);

		expect(found).toEqual(drift({ newcomers: [CONTROL] }));
	});

	it.each([
		["is clean now", { "src/Listed.ts": IS_CLEAN }],
		["is gone", {}],
	])("make the list stale when a listed file %s", async (_what, files) => {
		const found = await driftOf(files, ["src/Listed.ts"]);

		expect(found).toEqual(
			drift({ newcomers: [CONTROL], stale: ["src/Listed.ts"] }),
		);
	});

	it("keep an allowed text in its own file only", async () => {
		const found = await driftOf(
			{
				"src/Allowed.ts": NAMES_A_TRACKERS_TEAM,
				"src/Other.ts": NAMES_A_TRACKERS_TEAM,
			},
			[],
			[{ path: "src/Allowed.ts", text: "Select Linear Team" }],
		);

		expect(found).toEqual(drift({ newcomers: [CONTROL, "src/Other.ts"] }));
	});

	it("make an allowed text stale when its file no longer holds it", async () => {
		const found = await driftOf(
			{ "src/Allowed.ts": IS_CLEAN },
			[],
			[{ path: "src/Allowed.ts", text: "Select Linear Team" }],
		);

		expect(found).toEqual(
			drift({
				newcomers: [CONTROL],
				staleAllowed: ["src/Allowed.ts: Select Linear Team"],
			}),
		);
	});

	it("are never taken for none when the project is not there", async () => {
		const rule = await theRule();
		const missing = join(projectWith({}), "nowhere");

		expect(() => rule.findUnitWordDrift(missing, [])).toThrow(/could not read/);
	});

	it("are never taken for none when a folder cannot be read", async () => {
		const rule = await theRule();
		const root = projectWith({ "src/locked/Page.ts": TYPES_A_WORD });
		const locked = join(root, "src/locked");
		chmodSync(locked, 0o000);
		lockedFolders.push(locked);

		expect(() => rule.findUnitWordDrift(root, [])).toThrow(/could not read/);
	});
});
