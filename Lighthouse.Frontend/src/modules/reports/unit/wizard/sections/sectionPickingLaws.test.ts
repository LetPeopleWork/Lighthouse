import * as fc from "fast-check";
import { describe, expect, it } from "vitest";
import {
	anOfferedMetric,
	aTemplateList,
} from "../../../../../tests/ReportsTestKit";
import type { IReportSection, ReportMetricKey } from "../../../models/Report";
import { withNumberTicked } from "../thenAndNow/metricNumbers";
import {
	newReportOf,
	newThenAndNowDraft,
	type ThenAndNowDraft,
} from "../thenAndNow/thenAndNowDraft";
import { thenAndNowSections } from "../thenAndNow/thenAndNowSections";
import type { OfferedSection } from "./reportTypeSections";
import { groupsOf } from "./sectionPicking";

/**
 * How the picker lists what a report can hold: in groups once there are two kinds of sections to tell apart, as a
 * plain list otherwise, narrowed by a search that reads the names a person sees. And what a Then & Now report keeps
 * while its sections are moved, removed and added: every one of them, with its numbers.
 */

const offering = (
	...sections: [name: string, category?: string][]
): OfferedSection[] =>
	sections.map(([name, category], place) => ({
		key: `chart-${place}`,
		name,
		category,
	}));

/** The groups as they are read: "Speed (2): Lead Time, Throughput"; a plain list has no heading. */
const theListOf = (offered: OfferedSection[], search: string): string[] =>
	groupsOf(offered, search).map(
		({ heading, count, sections }) =>
			`${heading ?? "no heading"} (${count}): ${sections.map(({ name }) => name).join(", ")}`,
	);

const TWO_CATEGORIES = offering(
	["Lead Time", "Speed"],
	["Open Work", "Load"],
	["Throughput", "Speed"],
);

describe("the sections a picker lists", () => {
	it.each<[string, OfferedSection[], string, string[]]>([
		[
			"are a plain list without categories",
			offering(["Lead Time"], ["Open Work"]),
			"",
			["no heading (2): Lead Time, Open Work"],
		],
		[
			"are a plain list with a single category",
			offering(["Lead Time", "Speed"], ["Throughput", "Speed"]),
			"",
			["no heading (2): Lead Time, Throughput"],
		],
		[
			"are grouped with two categories, in the order these are first named",
			TWO_CATEGORIES,
			"",
			["Speed (2): Lead Time, Throughput", "Load (1): Open Work"],
		],
		[
			"come last without a category, which counts as a second one",
			offering(["Reading Guide"], ["Lead Time", "Speed"]),
			"",
			["Speed (1): Lead Time", "Other (1): Reading Guide"],
		],
		[
			"keep their heading, with the count of all it offers, while no other group matches",
			TWO_CATEGORIES,
			"lead",
			["Speed (2): Lead Time"],
		],
		[
			"are found in any letter case, with blanks around the search",
			TWO_CATEGORIES,
			"  OPEN w ",
			["Load (1): Open Work"],
		],
		["are not found by their key", TWO_CATEGORIES, "chart", []],
		["are not found by their category", TWO_CATEGORIES, "speed", []],
	])("%s", (_, offered, search, expected) => {
		expect(theListOf(offered, search)).toEqual(expected);
	});

	/** No name holds a "z", so a search for one finds nothing. */
	const aName = fc.string({
		unit: fc.constantFrom(..."abAB (.*"),
		minLength: 1,
		maxLength: 6,
	});
	const CATEGORIES = ["Speed", "Load", "Quality", "Forecast"];

	const anOffer = fc
		.constantFrom<(string | undefined)[]>(["Speed"], [undefined], CATEGORIES, [
			undefined,
			...CATEGORIES,
		])
		.chain((categories) =>
			fc.array(fc.tuple(aName, fc.constantFrom(...categories)), {
				maxLength: 30,
			}),
		)
		.map((sections) => offering(...sections));

	const anOfferAndASearch = anOffer.chain((offered) =>
		fc.record({
			offered: fc.constant(offered),
			search: fc.oneof(
				fc.constantFrom("", "z"),
				aName,
				fc
					.tuple(
						fc.constantFrom("", ...offered.map(({ name }) => name)),
						fc.nat(5),
					)
					.map(([name, from]) => ` ${name.slice(from).toUpperCase()} `),
			),
		}),
	);

	it("hold every match in exactly one group, as offered, under a heading that counts its whole category", async () => {
		await fc.assert(
			fc.property(anOfferAndASearch, ({ offered, search }) => {
				const groups = groupsOf(offered, search);
				const wanted = search.trim().toLowerCase();
				const kinds = new Set(offered.map(({ category }) => category));
				const placeOf = (section: OfferedSection) => offered.indexOf(section);

				expect(
					groups
						.flatMap(({ sections }) => sections)
						.sort((one, other) => placeOf(one) - placeOf(other)),
				).toEqual(
					offered.filter(({ name }) => name.toLowerCase().includes(wanted)),
				);
				const headings = groups.map(({ heading }) => heading);
				expect(new Set(headings).size).toBe(headings.length);

				for (const { heading, count, sections } of groups) {
					const places = sections.map(placeOf);
					expect(places).not.toEqual([]);
					expect(places).toEqual([...places].sort((a, b) => a - b));

					const itsCategory = sections[0].category;
					expect(
						sections.every(({ category }) => category === itsCategory),
					).toBe(true);
					expect(heading).toBe(
						kinds.size < 2 ? undefined : (itsCategory ?? "Other"),
					);
					expect(count).toBe(
						offered.filter(({ category }) => category === itsCategory).length,
					);
				}
			}),
			{ numRuns: 100 },
		);
	});
});

describe("the sections of a Then & Now report", () => {
	const METRICS: ReportMetricKey[] = [
		"cycle-time",
		"throughput",
		"wip",
		"work-item-age",
		"arrivals",
	];
	const templates = {
		...aTemplateList(),
		templates: [
			{
				templateKey: "then-and-now" as const,
				metrics: METRICS.map(anOfferedMetric),
			},
		],
	};
	const context = { templates, getTerm: (key: string) => key };
	const startingNumbersOf = (key: ReportMetricKey) =>
		anOfferedMetric(key).startingNumbers;

	const theSectionsStarting = (order: ReportMetricKey[]): IReportSection[] =>
		order.map((id) => ({
			id,
			metricSettings: { numbers: [...startingNumbersOf(id)] },
		}));

	type Command = [
		kind: "add" | "remove" | "up" | "down" | "number",
		ReportMetricKey,
	];

	const aCommand: fc.Arbitrary<Command> = fc.tuple(
		fc.constantFrom("add", "remove", "up", "down", "number"),
		fc.constantFrom(...METRICS),
	);
	/** A report whose sections were changed before, one read to be edited, or a new one nobody touched. */
	interface Start {
		from: "changed" | "read" | "new";
		order: ReportMetricKey[];
		shown: ReportMetricKey[];
	}

	const aStart: fc.Arbitrary<Start> = fc.oneof(
		fc.record({
			from: fc.constantFrom("changed" as const, "read" as const),
			order: fc.shuffledSubarray(METRICS, { minLength: METRICS.length }),
			shown: fc.subarray(METRICS),
		}),
		fc.constant<Start>({ from: "new", order: METRICS, shown: METRICS }),
	);

	const theDraftOf = ({ from, order, shown }: Start): ThenAndNowDraft => {
		if (from === "new") return newThenAndNowDraft();
		const sections = theSectionsStarting(order);
		return {
			...newThenAndNowDraft(),
			shownMetricKeys: shown,
			...(from === "read" ? { readSections: sections } : { sections }),
		};
	};

	/** What the report should be: the listed sections in order, and the numbers of every one, listed or not. */
	interface Model {
		listed: ReportMetricKey[];
		numbers: Record<string, string[]>;
	}

	const swapped = (
		listed: ReportMetricKey[],
		key: ReportMetricKey,
		step: 1 | -1,
	): ReportMetricKey[] => {
		const from = listed.indexOf(key);
		const neighbour = listed[from + step];
		return neighbour === undefined
			? listed
			: listed.with(from, neighbour).with(from + step, key);
	};

	/** The first number a metric offers is the one a command ticks, or unticks while it is ticked. */
	const withItsFirstNumberTurned = (
		numbers: string[],
		key: ReportMetricKey,
	): string[] => {
		const [first] = anOfferedMetric(key).numbers;
		return numbers.includes(first)
			? numbers.filter((number) => number !== first)
			: [first, ...numbers];
	};

	const modelAfter = (
		{ listed, numbers }: Model,
		[kind, key]: Command,
	): Model => {
		switch (kind) {
			case "add":
				return { numbers, listed: [...listed, key] };
			case "remove":
				return { numbers, listed: listed.filter((other) => other !== key) };
			case "up":
				return { numbers, listed: swapped(listed, key, -1) };
			case "down":
				return { numbers, listed: swapped(listed, key, 1) };
			case "number":
				return {
					listed,
					numbers: {
						...numbers,
						[key]: withItsFirstNumberTurned(numbers[key], key),
					},
				};
		}
	};

	const draftAfter = (
		draft: ThenAndNowDraft,
		{ numbers }: Model,
		[kind, key]: Command,
	): ThenAndNowDraft => {
		switch (kind) {
			case "add":
				return thenAndNowSections.add(draft, context, key);
			case "remove":
				return thenAndNowSections.remove(draft, context, key);
			case "up":
			case "down":
				return thenAndNowSections.move(draft, context, key, kind);
			case "number": {
				const [first] = anOfferedMetric(key).numbers;
				const ticked = !numbers[key].includes(first);
				return withNumberTicked(draft, templates, key, first, ticked);
			}
		}
	};

	/** The wizard adds only what is not in the report, and moves or removes only what is. */
	const canBeAsked = ({ listed }: Model, [kind, key]: Command): boolean =>
		kind === "number" || (kind === "add") !== listed.includes(key);

	/** What the server stores: the sections sent, or while none are sent those it has already. */
	const storedBy = (draft: ThenAndNowDraft): IReportSection[] =>
		newReportOf(draft, templates).sections ??
		draft.readSections ??
		theSectionsStarting(METRICS);

	const placesOfTheShown = (
		draft: ThenAndNowDraft,
		{ listed }: Model,
	): string[] =>
		storedBy(draft)
			.map(({ id }) => id)
			.filter((id) => (listed as string[]).includes(id));

	/** The stored list with only the hidden sections named, so their places can be compared. */
	const placesOfTheHidden = (
		draft: ThenAndNowDraft,
		{ listed }: Model,
	): string[] =>
		storedBy(draft).map(({ id }) =>
			(listed as string[]).includes(id) ? "shown" : id,
		);

	it("are all kept with their numbers whatever is moved, removed and added; a move passes one shown section and no hidden one", async () => {
		await fc.assert(
			fc.property(
				aStart,
				fc.array(aCommand, { maxLength: 20 }),
				(start, commands) => {
					let draft = theDraftOf(start);
					let model: Model = {
						listed: start.order.filter((key) => start.shown.includes(key)),
						numbers: Object.fromEntries(
							METRICS.map((key) => [key, startingNumbersOf(key)]),
						),
					};

					for (const command of commands) {
						if (!canBeAsked(model, command)) continue;
						const hiddenBefore = placesOfTheHidden(draft, model);
						draft = draftAfter(draft, model, command);
						model = modelAfter(model, command);
						if (command[0] === "up" || command[0] === "down") {
							expect(placesOfTheHidden(draft, model)).toEqual(hiddenBefore);
						}
					}

					expect(
						thenAndNowSections.inReport(draft, context).map(({ id }) => id),
					).toEqual(model.listed);
					expect(
						new Set(newReportOf(draft, templates).shownMetricKeys),
					).toEqual(new Set(model.listed));
					expect(placesOfTheShown(draft, model)).toEqual(model.listed);
					expect(storedBy(draft)).toHaveLength(METRICS.length);
					expect(
						Object.fromEntries(
							storedBy(draft).map(({ id, metricSettings }) => [
								id,
								metricSettings?.numbers,
							]),
						),
					).toEqual(model.numbers);
				},
			),
			{
				numRuns: 100,
				examples: [
					[
						{ from: "changed", order: METRICS, shown: ["cycle-time", "wip"] },
						[["up", "wip"]],
					],
					[
						{ from: "read", order: METRICS, shown: ["wip"] },
						[["add", "cycle-time"]],
					],
					[
						{ from: "new", order: METRICS, shown: METRICS },
						[
							["number", "wip"],
							["remove", "wip"],
							["add", "wip"],
						],
					],
				],
			},
		);
	});
});
