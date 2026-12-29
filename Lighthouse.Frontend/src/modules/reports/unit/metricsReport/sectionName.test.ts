import * as fc from "fast-check";
import { describe, expect, it } from "vitest";
import {
	type NamedSection,
	type SectionNameWords,
	sectionNameOf,
} from "./sectionName";

const NAMES: Record<string, string> = {
	"cycle-time-scatterplot": "Cycle Time Scatterplot",
	"work-item-aging": "Work Item Aging",
	"feature-size": "Feature Size",
};

const words: SectionNameWords = {
	getTerm: (key) =>
		({ cycleTime: "Cycle Time", workItemAge: "Work Item Age", sle: "SLE" })[
			key
		] ?? key,
	namedCycleTimeName: (id) =>
		({ 4: "Lead Time", 5: "Review Time" })[id] ?? null,
};

/** The values each chart can be set to, one member at a time, so that copies are often alike or differ in one member. */
const CHOICES: Record<string, Record<string, readonly unknown[]>> = {
	"cycle-time-scatterplot": {
		sleLine: [true, false],
		percentileLines: [[50], [85], []],
		hideOutliers: [true, false],
		namedCycleTime: [4, 5],
	},
	"work-item-aging": {
		sleLine: [true, false],
		ageLinesFrom: ["cycle-time", "work-item-age"],
		background: ["off", "pace-percentiles"],
	},
	"feature-size": {
		sizeAgainst: ["cycle-time", "closed-date"],
		states: [["done"], ["doing", "done"]],
	},
};

const aSection = fc.constantFrom(...Object.keys(CHOICES)).chain((chart) =>
	fc.record({
		chart: fc.constant(chart),
		title: fc.oneof(
			{ weight: 5, arbitrary: fc.constant(undefined) },
			{ weight: 1, arbitrary: fc.constantFrom("Ours", "Theirs") },
		),
		settings: fc.oneof(
			fc.constant(undefined),
			...Object.entries(CHOICES[chart]).map(([member, values]) =>
				fc.constantFrom(...values).map((value) => ({ [member]: value })),
			),
		),
	}),
);

const aReport: fc.Arbitrary<NamedSection[]> = fc
	.array(aSection, { minLength: 1, maxLength: 8 })
	.map((sections): NamedSection[] =>
		sections.map((section, index) => ({ ...section, id: `s${index + 1}` })),
	);

const namesOf = (sections: readonly NamedSection[]): string[] =>
	sections.map((section) =>
		sectionNameOf(
			section.title,
			NAMES[section.chart],
			section,
			sections,
			words,
		),
	);

const copiesOf = (
	section: NamedSection,
	sections: readonly NamedSection[],
): NamedSection[] => sections.filter(({ chart }) => chart === section.chart);

const scatterplot = (
	id: string,
	more: Partial<NamedSection> = {},
): NamedSection => ({ id, chart: "cycle-time-scatterplot", ...more });

const seen = { identicalCopies: 0, oneMemberApart: 0, once: 0 };

/** Counts the kinds of report the law has been tried on, so that it cannot hold on empty cases. */
const count = (
	section: NamedSection,
	copies: readonly NamedSection[],
): void => {
	const settings = JSON.stringify(section.settings);
	const alike = copies.filter(
		(copy) => JSON.stringify(copy.settings) === settings,
	);
	if (alike.length > 1) seen.identicalCopies++;
	const plain = copies.some((copy) => copy.settings === undefined);
	if (section.settings && plain) seen.oneMemberApart++;
	if (copies.length === 1) seen.once++;
};

const theNamesHold = (sections: NamedSection[]): void => {
	const names = namesOf(sections);
	const untitled: string[] = [];
	for (const [index, section] of sections.entries()) {
		const copies = copiesOf(section, sections);
		count(section, copies);
		if (section.title) {
			expect(names[index]).toBe(section.title);
			continue;
		}
		untitled.push(names[index]);
		if (copies.length === 1) expect(names[index]).toBe(NAMES[section.chart]);
	}
	expect(new Set(untitled).size).toBe(untitled.length);
};

describe("The name of a section", () => {
	it("is the title where there is one, never the same as another untitled one, and the plain chart name for a chart that is there once", async () => {
		await fc.assert(fc.property(aReport, theNamesHold));

		expect(seen.identicalCopies).toBeGreaterThan(0);
		expect(seen.oneMemberApart).toBeGreaterThan(0);
		expect(seen.once).toBeGreaterThan(0);
	});

	it("tells copies apart by the Cycle Time each one shows", () => {
		const named = scatterplot("s2", { settings: { namedCycleTime: 4 } });

		const names = namesOf([scatterplot("s1"), named]);

		expect(names[1]).toBe("Cycle Time Scatterplot (Lead Time)");
		expect(names[0]).not.toBe(names[1]);
	});

	it("numbers copies that do not differ, in the report's order", () => {
		const names = namesOf([
			scatterplot("s1"),
			scatterplot("s2"),
			scatterplot("s3"),
		]);

		expect(names).toEqual([
			"Cycle Time Scatterplot",
			"Cycle Time Scatterplot 2",
			"Cycle Time Scatterplot 3",
		]);
	});

	it.each([
		["", "Cycle Time Scatterplot"],
		["   ", "Cycle Time Scatterplot"],
		["Lead time", "Lead time"],
	])("with the title %j reads %j", (title, expected) => {
		expect(namesOf([scatterplot("s1", { title })])).toEqual([expected]);
	});
});

/** The settings of each chart as the server offers them; its own tests read the same file. */
const shared = Object.values(
	import.meta.glob("../../samples/report-chart-settings.json", {
		eager: true,
		import: "default",
	}),
)[0];

describe("The table of settings per chart that server and browser share", () => {
	it("gives each of the three charts exactly its settings", () => {
		expect(shared).toEqual({
			"cycle-time-scatterplot": expect.arrayContaining([
				"sleLine",
				"percentileLines",
				"hideOutliers",
				"namedCycleTime",
			]),
			"work-item-aging": expect.arrayContaining([
				"sleLine",
				"percentileLines",
				"ageLinesFrom",
				"background",
			]),
			"feature-size": expect.arrayContaining([
				"percentileLines",
				"sizeAgainst",
				"states",
			]),
		});
		expect(
			Object.values(shared as Record<string, string[]>).flat(),
		).toHaveLength(11);
	});
});
