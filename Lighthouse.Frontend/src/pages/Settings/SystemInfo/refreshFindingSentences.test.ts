import { describe, expect, it } from "vitest";
import type {
	RefreshFinding,
	RefreshFindingKind,
	RefreshFindingSetting,
	RefreshLog,
} from "../../../models/SystemInfo/RefreshLog";
import {
	asOfLabelFor,
	findingsShownFor,
	sentenceFor,
} from "./refreshFindingSentences";

const bothWays = (named: string, seen: string[]): RefreshFinding => ({
	kind: "NamedLinkPointsBothWays",
	setting: "DependencyField",
	named,
	seen,
});

const matchedNothing = (seen: string[]): RefreshFinding => ({
	kind: "NamedLinkMatchedNothing",
	setting: "DependencyField",
	named: "depends on",
	seen,
});

describe("the sentence a refresh finding reads as", () => {
	it("a link type named by its name asks which of its two ends is meant", () => {
		expect(sentenceFor(bothWays("Blocks", ["blocks", "is blocked by"]))).toBe(
			'The Dependency Field names "Blocks", which points both ways. Name one end: "blocks" or "is blocked by".',
		);
	});

	it("a link type whose two ends share one phrase does not advise the name that failed", () => {
		expect(
			sentenceFor(bothWays("relates to", ["relates to", "Relates To"])),
		).toBe('The Dependency Field names "relates to", which points both ways.');
	});

	it("a kind this browser does not know reads as nothing", () => {
		expect(
			sentenceFor({
				...bothWays("Blocks", []),
				kind: "SomeLaterKind" as RefreshFindingKind,
			}),
		).toBeNull();
	});

	it("a setting this browser does not know reads as nothing", () => {
		expect(
			sentenceFor({
				...bothWays("Blocks", []),
				setting: "SomeLaterField" as RefreshFindingSetting,
			}),
		).toBeNull();
	});

	it.each<[RefreshFindingSetting, string]>([
		["ParentOverrideField", "One of the Parent sources"],
		["DependencyField", "The Dependency Field"],
		["SizeEstimateField", "The Size Estimate Field"],
		["FeatureOwnerField", "The Feature Owner Field"],
		["EstimationField", "The Estimation Field"],
	])("the %s is named as the screen labels it", (setting, subject) => {
		expect(sentenceFor({ ...bothWays("Blocks", []), setting })).toBe(
			`${subject} names "Blocks", which points both ways.`,
		);
	});

	it.each([
		["one phrase", ["blocks"]],
		["three phrases", ["blocks", "is blocked by", "gates"]],
	])("a link type offering %s is not advised as two ends", (_, seen) => {
		expect(sentenceFor(bothWays("Blocks", seen))).toBe(
			'The Dependency Field names "Blocks", which points both ways.',
		);
	});

	it("a named link nothing carries is worded in the default term when none is given", () => {
		expect(sentenceFor(matchedNothing(["relates to"]))).toBe(
			'The Dependency Field names "depends on", and no Feature carries that link. Links seen: relates to.',
		);
	});

	it("a named link nothing carries, on Features carrying no links at all, lists none", () => {
		expect(sentenceFor(matchedNothing([]), "Epic")).toBe(
			'The Dependency Field names "depends on", and no Epic carries that link.',
		);
	});

	it("a named link nothing carries lists every link that was seen", () => {
		expect(
			sentenceFor(matchedNothing(["is blocked by", "relates to"]), "Epic"),
		).toBe(
			'The Dependency Field names "depends on", and no Epic carries that link. Links seen: is blocked by, relates to.',
		);
	});

	it.each<[RefreshFindingSetting, string]>([
		["ParentOverrideField", "One of the Parent sources"],
		["FeatureOwnerField", "The Epic Owner Field"],
	])(
		"a relation type named in the %s says only the Dependency Field reads one",
		(setting, subject) => {
			expect(
				sentenceFor(
					{
						kind: "RelationTypeCannotBeReadHere",
						setting,
						named: "Contoso.DependsOn-Forward",
						seen: [],
					},
					"Epic",
				),
			).toBe(
				`${subject} points at an Azure DevOps relation type, which only the Dependency Field reads.`,
			);
		},
	);

	it("a relation type with no direction is advised a type with two ends", () => {
		expect(
			sentenceFor({
				kind: "RelationTypeHasNoDirection",
				setting: "DependencyField",
				named: "System.LinkTypes.Related",
				seen: [],
			}),
		).toBe(
			'The Dependency Field names "System.LinkTypes.Related", which has no direction. Name a relation type with two ends, such as "System.LinkTypes.Dependency-Reverse".',
		);
	});

	it("a relation type named without its end is advised both of its ends, built from what was typed", () => {
		expect(
			sentenceFor({
				kind: "RelationTypeNamedWithoutItsEnd",
				setting: "DependencyField",
				named: "Contoso.DependsOn",
				seen: ["contoso.dependson-forward", "contoso.dependson-reverse"],
			}),
		).toBe(
			'The Dependency Field names "Contoso.DependsOn" without its end. Name one end: "Contoso.DependsOn-Forward" or "Contoso.DependsOn-Reverse".',
		);
	});
});

describe("the sentence a parent source that matched nothing reads as", () => {
	it("names the entry and says the next source was read", () => {
		expect(
			sentenceFor({
				kind: "ParentSourceMatchedNothing",
				setting: "ParentOverrideField",
				named: "Epic Name",
				seen: [],
				hadANextSource: true,
			}),
		).toBe(
			'Parent source "Epic Name" matched no field and no link type. The next source in the list was read instead.',
		);
	});

	it("names the last entry of the list without claiming a next source was read", () => {
		expect(
			sentenceFor({
				kind: "ParentSourceMatchedNothing",
				setting: "ParentOverrideField",
				named: "Epic Name",
				seen: [],
				hadANextSource: false,
			}),
		).toBe('Parent source "Epic Name" matched no field and no link type.');
	});

	it("claims no next source for a finding stored before it said what came after it", () => {
		expect(
			sentenceFor({
				kind: "ParentSourceMatchedNothing",
				setting: "ParentOverrideField",
				named: "Epic Name",
				seen: [],
			}),
		).toBe('Parent source "Epic Name" matched no field and no link type.');
	});
});

describe("the sentence cards that could not be read get", () => {
	const unreadable = (cards: string[]) =>
		({
			kind: "CardsCouldNotBeRead" as RefreshFindingKind,
			named: "",
			seen: cards,
		}) as RefreshFinding;

	const withoutATitle = (count: number) =>
		unreadable(
			Array.from(
				{ length: count },
				(_, index) => `LH1-${index + 1} (no title)`,
			),
		);

	it.each([
		[
			"one card",
			["LH1-40 (no title)"],
			"1 card could not be read: LH1-40 (no title).",
		],
		[
			"two cards",
			["LH1-12 (status differs from its last move)", "LH1-40 (no title)"],
			"2 cards could not be read: LH1-12 (status differs from its last move), LH1-40 (no title).",
		],
	])("names %s with the reason, and no setting", (_, cards, sentence) => {
		expect(sentenceFor(unreadable(cards))).toBe(sentence);
	});

	it.each([
		[20, "LH1-19 (no title), LH1-20 (no title)."],
		[23, "LH1-19 (no title), LH1-20 (no title) and 3 more."],
	])("counts all %i cards and names at most 20", (count, end) => {
		const sentence = sentenceFor(withoutATitle(count)) ?? "no sentence";

		expect(sentence.split(" LH1-1 ")[0]).toBe(
			`${count} cards could not be read:`,
		);
		expect(sentence.slice(-end.length)).toBe(end);
	});
});

describe("the date a refresh finding is shown as of", () => {
	it.each([
		["01", "Jan"],
		["02", "Feb"],
		["03", "Mar"],
		["04", "Apr"],
		["05", "May"],
		["06", "Jun"],
		["07", "Jul"],
		["08", "Aug"],
		["09", "Sep"],
		["10", "Oct"],
		["11", "Nov"],
		["12", "Dec"],
	])("a full download in month %s is named %s", (month, name) => {
		expect(asOfLabelFor(`2026-${month}-06T07:05:00`)).toBe(
			`as of the full download on 6 ${name}, 07:05`,
		);
	});

	it("a time that cannot be read gives no label", () => {
		expect(asOfLabelFor("not a time")).toBeNull();
	});
});

describe("the findings a unit's refresh history shows", () => {
	const aRow = (
		id: number,
		findings: RefreshFinding[] | undefined,
	): RefreshLog => ({
		id,
		type: "Portfolio",
		level: 2,
		entityId: 5,
		entityName: "Payments Platform",
		itemCount: 3,
		durationMs: 400,
		executedAt: "2026-10-16T10:00:00",
		success: true,
		cancelled: false,
		...(findings === undefined
			? {}
			: {
					latestFullRunFindings: findings,
					latestFullRunAt: "2026-10-16T09:12:00",
				}),
	});

	it("are read from the first row that carries any, passing over rows that carry none", () => {
		expect(
			findingsShownFor(
				[aRow(1, undefined), aRow(2, [matchedNothing([])])],
				"Epic",
			),
		).toEqual({
			sentences: [
				'The Dependency Field names "depends on", and no Epic carries that link.',
			],
			asOfLabel: "as of the full download on 16 Oct, 09:12",
		});
	});

	it("are none, with no label, when no row carries any", () => {
		expect(findingsShownFor([aRow(1, undefined)], "Epic")).toEqual({
			sentences: [],
			asOfLabel: null,
		});
	});

	it("leave out a finding this browser cannot word", () => {
		const unknown: RefreshFinding = {
			...matchedNothing([]),
			kind: "SomeLaterKind" as RefreshFindingKind,
		};

		expect(
			findingsShownFor([aRow(1, [unknown, matchedNothing([])])], "Epic")
				.sentences,
		).toEqual([
			'The Dependency Field names "depends on", and no Epic carries that link.',
		]);
	});

	it("are none, with no label, when only findings this browser cannot word were recorded", () => {
		const unknown: RefreshFinding = {
			...matchedNothing([]),
			kind: "SomeLaterKind" as RefreshFindingKind,
		};

		expect(findingsShownFor([aRow(1, [unknown])], "Epic")).toEqual({
			sentences: [],
			asOfLabel: null,
		});
	});
});
