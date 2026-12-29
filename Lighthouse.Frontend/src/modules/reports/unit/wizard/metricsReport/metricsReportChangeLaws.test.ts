import * as fc from "fast-check";
import { assert, describe, expect, it } from "vitest";
import { aTemplateList } from "../../../../../tests/ReportsTestKit";
import { definitionOf } from "../reportTypes";
import { metricsReportSections } from "./metricsReportSections";

/**
 * What a change of a metrics report sends, however its charts were moved, removed and added in the wizard: held against a
 * plain list of what the user sees, and against what the server had stored.
 */

const templates = aTemplateList();
const context = { templates, getTerm: (key: string) => key };

/** A chart only a later version can draw; the wizard does not list it. */
const LATER = "burn-up";
const CHARTS = ["throughput", "arrivals", "work-item-aging"];
const STORED_DAYS = 45;

interface Section {
	/** Missing for a section the server has not stored yet. */
	id?: string;
	chart: string;
}

interface Sent {
	name: string;
	metrics?: {
		daysBack?: number | null;
		sections?: { id?: string | null; chart: string }[] | null;
	};
}

/** The place counts within the charts listed at that moment and starts anew after the last; only an add reads the chart. */
type Command = [
	kind: "add" | "remove" | "up" | "down",
	place: number,
	chart: string,
];

const isListed = ({ chart }: Section) => chart !== LATER;

const theReportHolding = (sections: Section[]) => ({
	templateKey: "metrics",
	id: 5,
	name: "How we are doing",
	ownerLevel: 1,
	ownerId: 7,
	createdOn: "2026-09-01",
	concurrencyToken: "token-1",
	notesInPdf: "NONE",
	metrics: {
		daysBack: STORED_DAYS,
		from: "2026-08-19",
		to: "2026-10-02",
		sections,
	},
});

const swapped = (listed: Section[], one: number, other: number): Section[] =>
	listed[other] === undefined
		? listed
		: listed.with(one, listed[other]).with(other, listed[one]);

const modelAfter = (
	listed: Section[],
	[kind, place, chart]: Command,
): Section[] => {
	if (kind === "add") return [...listed, { chart }];
	if (listed.length === 0) return listed;
	const at = place % listed.length;
	if (kind === "remove") return listed.filter((_, other) => other !== at);
	return swapped(listed, at, kind === "up" ? at - 1 : at + 1);
};

type Draft = Parameters<typeof metricsReportSections.add>[0];

const draftAfter = (draft: Draft, [kind, place, chart]: Command): Draft => {
	if (kind === "add") return metricsReportSections.add(draft, context, chart);
	const listed = metricsReportSections.inReport(draft, context);
	if (listed.length === 0) return draft;
	const { id } = listed[place % listed.length];
	return kind === "remove"
		? metricsReportSections.remove(draft, context, id)
		: metricsReportSections.move(draft, context, id, kind);
};

const byId = (one: Section, other: Section) =>
	(one.id ?? "").localeCompare(other.id ?? "");

const aStoredList: fc.Arbitrary<Section[]> = fc
	.shuffledSubarray(
		Array.from({ length: 12 }, (_, index) => `s${index + 1}`),
		{ minLength: 1, maxLength: 8 },
	)
	.chain((ids) =>
		fc.tuple(
			...ids.map((id) =>
				fc.record({
					id: fc.constant(id),
					chart: fc.constantFrom(...CHARTS, LATER),
				}),
			),
		),
	);

const aCommand: fc.Arbitrary<Command> = fc.tuple(
	fc.constantFrom("add", "remove", "up", "down"),
	fc.nat(7),
	fc.constantFrom(...CHARTS),
);

const theDays = fc.oneof(
	fc.constant(STORED_DAYS),
	fc.integer({ min: 1, max: 3650 }),
);

const TWICE_THE_SAME: Section[] = [
	{ id: "s4", chart: "throughput" },
	{ id: "s2", chart: "arrivals" },
	{ id: "s7", chart: "throughput" },
];
const ONE_NOT_LISTED: Section[] = [
	{ id: "s1", chart: "throughput" },
	{ id: "s9", chart: LATER },
	{ id: "s3", chart: "arrivals" },
];

describe("what a change of a metrics report sends", () => {
	it("is the listed charts in the listed order, with an id for exactly those that were stored, and nothing about days and charts while they are as they were", async () => {
		const { edit } = definitionOf("metrics");
		assert(edit !== undefined, "a metrics report cannot be changed");

		await fc.assert(
			fc.property(
				aStoredList,
				fc.array(aCommand, { maxLength: 20 }),
				theDays,
				(stored, commands, days) => {
					const before = stored.filter(isListed);
					const listed = commands.reduce(
						(model, command) => modelAfter(model, command),
						before,
					);
					const draft = commands.reduce(
						(changed, command) => draftAfter(changed, command),
						edit.draftOf(theReportHolding(stored) as never),
					);
					const change: object = edit.toChange(
						{ ...draft, daysBack: String(days) },
						templates,
					);
					const { name, metrics } = change as Sent;

					expect(
						metricsReportSections
							.inReport(draft, context)
							.map(({ key }) => key),
					).toEqual(listed.map(({ chart }) => chart));

					// What is not named stays as it is stored.
					const sections = (metrics?.sections ?? stored).map(
						({ id, chart }): Section => ({ id: id ?? undefined, chart }),
					);
					expect(metrics?.daysBack ?? STORED_DAYS).toBe(days);
					expect(sections.filter(isListed)).toEqual(listed);
					expect(
						sections.filter((section) => !isListed(section)).sort(byId),
					).toEqual(stored.filter((section) => !isListed(section)).sort(byId));

					const isUnchanged =
						days === STORED_DAYS &&
						listed.length === before.length &&
						listed.every(({ id }, place) => id === before[place].id);
					expect(metrics === undefined).toBe(isUnchanged);
					expect(name).toBe("How we are doing");
				},
			),
			{
				numRuns: 100,
				examples: [
					[TWICE_THE_SAME, [], STORED_DAYS],
					[TWICE_THE_SAME, [], 60],
					[TWICE_THE_SAME, [["remove", 0, "arrivals"]], STORED_DAYS],
					[
						TWICE_THE_SAME,
						[
							["remove", 2, "throughput"],
							["add", 0, "throughput"],
						],
						STORED_DAYS,
					],
					[
						TWICE_THE_SAME,
						[
							["up", 1, "arrivals"],
							["down", 0, "arrivals"],
						],
						STORED_DAYS,
					],
					[ONE_NOT_LISTED, [["up", 1, "arrivals"]], STORED_DAYS],
				],
			},
		);
	});
});
