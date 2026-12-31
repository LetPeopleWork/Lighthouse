import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { parseSync } from "vite";

/** One breach: how the word got there, and the text as a reader of the code sees it. */
export interface UnitWordFinding {
	readonly kind: "term-read" | "typed-word";
	readonly text: string;
}

/** One exact text that may stay, in one file only. */
export interface AllowedText {
	readonly path: string;
	readonly text: string;
}

/** How a tree differs from what is listed and allowed; every entry is a path from the frontend root. */
export interface UnitWordDrift {
	/** Files that break the rule and are not listed. */
	readonly newcomers: readonly string[];
	/** Listed files that are clean or gone. */
	readonly stale: readonly string[];
	/** Allowed texts that no longer keep anything, as "path: text". */
	readonly staleAllowed: readonly string[];
}

const ENTRY_FILES: ReadonlySet<string> = new Set([
	"src/models/Levels/wordsOfLevel.ts",
	"src/hooks/useWords.ts",
	"src/hooks/ItemSizeWord.ts",
	"src/models/TerminologyKeys.ts",
	"src/services/TerminologyContext.tsx",
	"src/modules/flow-metrics/dashboard/WordsOfUnit.tsx",
]);

const CODE_FILE = /\.[cm]?[jt]sx?$/;
const NOT_PRODUCTION =
	/^src\/(tests|generated)\/|\.test\.|(Kit|Fixture)\.tsx?$/;

const UNIT_TERM_KEY = /^(TEAMS?|PORTFOLIOS?|WORK_ITEMS?|FEATURES?)$/;
const UNIT_TERM_NAME = /^(teams?|portfolios?|workItems?|features?)$/;
const UNIT_WORD = /\b(teams?|portfolios?)\b/i;

/** A file that holds none of these can hold no breach, so it is not parsed. */
const WORTH_PARSING =
	/\b(teams?|portfolios?)\b|TERMINOLOGY_KEYS\s*(\?\.|\.)?\s*(\[\s*)?["'`]?(TEAM|PORTFOLIO|WORK_ITEM|FEATURE)|getTerm\s*(\?\.)?\s*\(\s*["'`]/i;

/** The names under which even a single word is shown to a user. */
const SHOWN_TO_A_USER: ReadonlySet<string> = new Set([
	"label",
	"title",
	"aria-label",
	"placeholder",
	"headerName",
	"description",
	"premiumExtraInfo",
	"defaultTooltip",
]);

type Node = Record<string, unknown> & { type: string };

const isNode = (value: unknown): value is Node =>
	typeof value === "object" &&
	value !== null &&
	typeof (value as Node).type === "string";

const nodesIn = (value: unknown): Node[] =>
	(Array.isArray(value) ? value : [value]).filter(isNode);

const nameOf = (node: unknown): string | undefined => {
	if (!isNode(node)) {
		return undefined;
	}
	const name = node.name ?? node.value;
	return typeof name === "string" ? name : undefined;
};

/** The text a node holds, if it is a place text is written. */
const textOf = (node: Node): string | undefined => {
	if (node.type === "JSXText" || node.type === "Literal") {
		return typeof node.value === "string" ? node.value : undefined;
	}
	if (node.type === "TemplateElement") {
		const value = node.value as { cooked?: string; raw: string };
		return value.cooked ?? value.raw;
	}
	return undefined;
};

/** A string written out, as a literal or as a template with nothing put into it. */
const stringOf = (node: unknown): string | undefined => {
	if (!isNode(node)) {
		return undefined;
	}
	if (node.type === "TemplateLiteral") {
		return nodesIn(node.expressions).length === 0
			? textOf(nodesIn(node.quasis)[0])
			: undefined;
	}
	return node.type === "Literal" ? textOf(node) : undefined;
};

const isTermRead = (node: Node): boolean => {
	if (node.type === "MemberExpression") {
		return (
			nameOf(node.object) === "TERMINOLOGY_KEYS" &&
			UNIT_TERM_KEY.test(nameOf(node.property) ?? stringOf(node.property) ?? "")
		);
	}
	return (
		node.type === "CallExpression" &&
		nameOf(node.callee) === "getTerm" &&
		UNIT_TERM_NAME.test(stringOf(nodesIn(node.arguments)[0]) ?? "")
	);
};

const isConsoleCall = (node: Node): boolean =>
	node.type === "CallExpression" &&
	isNode(node.callee) &&
	nameOf(node.callee.object) === "console";

const isNewError = (node: Node): boolean =>
	node.type === "NewExpression" && nameOf(node.callee) === "Error";

/** The parts of a node that no rule looks at: where a module is found, and what goes to a developer. */
const notLookedAt = (node: Node): readonly string[] => {
	if (node.type.startsWith("Import") || node.type.startsWith("Export")) {
		return ["source"];
	}
	return isConsoleCall(node) || isNewError(node) ? ["arguments"] : [];
};

const typedWord = (
	node: Node,
	shownToAUser: boolean,
): UnitWordFinding | undefined => {
	const written = textOf(node);
	if (written === undefined || !UNIT_WORD.test(written)) {
		return undefined;
	}
	const text = written.replace(/\s+/g, " ").trim();
	const read = shownToAUser || node.type === "JSXText" || /\s/.test(written);
	return read ? { kind: "typed-word", text } : undefined;
};

/** Whether what a node holds under `field` is shown to a user, given whether the node itself is. */
const showsItsPart = (node: Node, field: string, shown: boolean): boolean => {
	switch (node.type) {
		case "JSXAttribute":
			return SHOWN_TO_A_USER.has(nameOf(node.name) ?? "");
		case "Property":
			return field === "value" && SHOWN_TO_A_USER.has(nameOf(node.key) ?? "");
		case "JSXElement":
		case "JSXFragment":
			return field === "children";
		case "JSXExpressionContainer":
		case "TemplateLiteral":
			return shown;
		case "ConditionalExpression":
			return shown && field !== "test";
		case "LogicalExpression":
			return shown;
		default:
			return false;
	}
};

const collect = (
	node: Node,
	shown: boolean,
	found: UnitWordFinding[],
): void => {
	if (isTermRead(node)) {
		found.push({ kind: "term-read", text: "" });
	}
	const typed = typedWord(node, shown);
	if (typed !== undefined) {
		found.push(typed);
	}
	const skipped = notLookedAt(node);
	for (const [field, value] of Object.entries(node)) {
		if (skipped.includes(field)) {
			continue;
		}
		for (const part of nodesIn(value)) {
			collect(part, showsItsPart(node, field, shown), found);
		}
	}
};

const isLookedAt = (path: string): boolean =>
	!ENTRY_FILES.has(path) && !NOT_PRODUCTION.test(path);

/** `path` is the file's path from the frontend root; `allowedTexts` are exact texts that may stay. */
export const findUnitWords = (
	path: string,
	source: string,
	allowedTexts: readonly string[] = [],
): readonly UnitWordFinding[] => {
	if (!isLookedAt(path) || !WORTH_PARSING.test(source)) {
		return [];
	}
	const { program, errors } = parseSync(path, source);
	if (errors.length > 0) {
		throw new Error(`could not read ${path}: ${errors[0].message}`);
	}
	const found: UnitWordFinding[] = [];
	collect(program as unknown as Node, false, found);
	return found.filter(
		(finding) =>
			finding.kind === "term-read" || !allowedTexts.includes(finding.text),
	);
};

const codeFilesUnder = (root: string, folder: string): string[] => {
	try {
		return readdirSync(join(root, folder), { withFileTypes: true }).flatMap(
			(entry) => {
				const path = `${folder}/${entry.name}`;
				if (entry.isDirectory()) {
					return codeFilesUnder(root, path);
				}
				return CODE_FILE.test(entry.name) ? [path] : [];
			},
		);
	} catch (error) {
		throw new Error(`could not read ${join(root, folder)}: ${String(error)}`);
	}
};

/** Reads every code file under `root`/src and throws when a part of the tree cannot be read. */
export const findUnitWordDrift = (
	root: string,
	listed: readonly string[],
	allowed: readonly AllowedText[] = [],
): UnitWordDrift => {
	const breaking = new Set<string>();
	const kept = new Set<string>();
	// Left-out files are not even read: the tests are half of the tree.
	for (const path of codeFilesUnder(root, "src").filter(isLookedAt)) {
		const allowedHere = allowed.filter((each) => each.path === path);
		for (const finding of findUnitWords(
			path,
			readFileSync(join(root, path), "utf8"),
		)) {
			const staying = allowedHere.find(
				(each) => finding.kind === "typed-word" && each.text === finding.text,
			);
			if (staying === undefined) {
				breaking.add(path);
			} else {
				kept.add(`${path}: ${staying.text}`);
			}
		}
	}
	return {
		newcomers: [...breaking]
			.filter((path) => !listed.includes(path))
			.sort((one, other) => one.localeCompare(other)),
		stale: listed.filter((path) => !breaking.has(path)),
		staleAllowed: allowed
			.map((each) => `${each.path}: ${each.text}`)
			.filter((entry) => !kept.has(entry)),
	};
};
