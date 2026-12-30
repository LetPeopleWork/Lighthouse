import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { sizeTitleOf } from "../../../../utils/charts/chartWords";
import type { ListSettings } from "./itemList";
import {
	type StoredChartSettings,
	settingsOfEachChart,
} from "./reportChartSettings";

/** A section of a report as the page holds it, its settings as the server answers them. */
export interface NamedSection {
	readonly id: string;
	readonly chart: string;
	readonly title?: string | null;
	readonly settings?: Readonly<Record<string, unknown>> | null;
	readonly showChart?: boolean;
	readonly list?: ListSettings | null;
}

/** What of a section's list its name says, where the copies of a chart differ in it. */
const listWords = ({ showChart, list }: NamedSection): string | null => {
	if (!list) return null;
	return showChart === false ? "list" : "chart and list";
};

/** What a name needs beside the report itself. */
export interface SectionNameWords {
	readonly getTerm: (key: string) => string;
	/** What the unit calls the items whose size is measured. */
	readonly sizedItems: string;
	/** The name of a Cycle Time of the unit's own, or null when it no longer exists. */
	readonly namedCycleTimeName: (id: number) => string | null;
}

export const sizeAxisWords = (
	value: string,
	getTerm: SectionNameWords["getTerm"],
): string =>
	({
		estimate: "Estimate",
		"cycle-time": getTerm(TERMINOLOGY_KEYS.CYCLE_TIME),
		"closed-date": "Closed Date",
	})[value] ?? value;

export const ageSourceWords = (
	value: string,
	getTerm: SectionNameWords["getTerm"],
): string =>
	getTerm(
		value === "work-item-age"
			? TERMINOLOGY_KEYS.WORK_ITEM_AGE
			: TERMINOLOGY_KEYS.CYCLE_TIME,
	);

export const percentilesOfWords = (
	value: string,
	getTerm: SectionNameWords["getTerm"],
): string =>
	value === "work-item-age"
		? getTerm(TERMINOLOGY_KEYS.WORK_ITEM_AGE)
		: `${getTerm(TERMINOLOGY_KEYS.CYCLE_TIME)} ${value.replace("cycle-time-", "")} days`;

export const measureWords = (
	value: string,
	{ getTerm, sizedItems }: Pick<SectionNameWords, "getTerm" | "sizedItems">,
): string =>
	({
		throughput: getTerm(TERMINOLOGY_KEYS.THROUGHPUT),
		"work-item-age": getTerm(TERMINOLOGY_KEYS.WORK_ITEM_AGE),
		"work-in-progress": getTerm(TERMINOLOGY_KEYS.WIP),
		"cycle-time": getTerm(TERMINOLOGY_KEYS.CYCLE_TIME),
		arrivals: "Arrivals",
		"feature-size": sizeTitleOf(sizedItems),
	})[value] ?? value;

export const STATE_WORDS: Record<string, string> = {
	"to-do": "To Do",
	doing: "In Progress",
	done: "Done",
};

type Words = {
	[Member in keyof Required<StoredChartSettings>]: (
		value: NonNullable<StoredChartSettings[Member]>,
		words: SectionNameWords,
	) => string | null;
};

const inWords: Words = {
	sleLine: (shown, { getTerm }) =>
		`${shown ? "" : "no "}${getTerm(TERMINOLOGY_KEYS.SLE)} line`,
	percentileLines: (lines) =>
		lines.length === 0
			? "no percentile lines"
			: [...lines]
					.sort((one, other) => one - other)
					.map((line) => `${line}%`)
					.join(", "),
	hideOutliers: (hidden) => `outliers ${hidden ? "hidden" : "shown"}`,
	namedCycleTime: (id, { namedCycleTimeName }) => namedCycleTimeName(id),
	ageLinesFrom: (value, { getTerm }) =>
		`${ageSourceWords(value, getTerm)} lines`,
	background: (value) =>
		value === "off" ? "no background" : "pace percentiles",
	sizeAgainst: (value, { getTerm }) => sizeAxisWords(value, getTerm),
	states: (states) =>
		Object.keys(STATE_WORDS)
			.filter((state) => states.includes(state))
			.map((state) => STATE_WORDS[state])
			.join(", "),
	filtered: (isFiltered, { getTerm }) =>
		`${isFiltered ? "filtered" : "all"} ${getTerm(TERMINOLOGY_KEYS.THROUGHPUT)}`,
	wipLimitLine: (shown, { getTerm }) =>
		`${shown ? "" : "no "}${getTerm(TERMINOLOGY_KEYS.WIP)} limit line`,
	trendLine: (shown) => `${shown ? "" : "no "}trend line`,
	percentilesOf: (value, { getTerm }) => percentilesOfWords(value, getTerm),
	horizonDays: (days) => `${days} days`,
	metric: (value, words) => measureWords(value, words),
};

const settingOf = (
	{ settings }: NamedSection,
	member: keyof StoredChartSettings,
) => (settings as StoredChartSettings | null | undefined)?.[member] ?? null;

const comparable = (value: unknown): string =>
	JSON.stringify(
		Array.isArray(value)
			? value.map(String).sort((one, other) => one.localeCompare(other))
			: value,
	);

/** The chart's name, followed by what this section is set to where the copies of the chart differ. */
const toldApart = (
	chartName: string,
	section: NamedSection,
	copies: readonly NamedSection[],
	words: SectionNameWords,
): string => {
	const differing = (settingsOfEachChart[section.chart] ?? []).filter(
		(member) =>
			new Set(copies.map((copy) => comparable(settingOf(copy, member)))).size >
			1,
	);
	const values = differing.flatMap((member) => {
		const value = settingOf(section, member);
		const said = value === null ? null : inWords[member](value as never, words);
		return said === null ? [] : [said];
	});
	const list =
		new Set(copies.map(listWords)).size > 1 ? listWords(section) : null;
	if (list !== null) values.push(list);
	return values.length === 0
		? chartName
		: `${chartName} (${values.join(", ")})`;
};

/** The name of the unit's own Cycle Time with that id, if the unit still has it. */
export const namedCycleTimeNameIn =
	(
		definitions:
			| readonly { readonly id: number; readonly name: string }[]
			| undefined,
	) =>
	(id: number): string | null =>
		definitions?.find((definition) => definition.id === id)?.name ?? null;

/** What a section of a report is called. */
export const sectionNameOf = (
	title: string | null | undefined,
	chartName: string,
	section: NamedSection,
	sections: readonly NamedSection[],
	words: SectionNameWords,
): string => {
	if (title?.trim()) return title;
	const copies = sections.filter(({ chart }) => chart === section.chart);
	if (copies.length < 2) return chartName;
	const name = toldApart(chartName, section, copies, words);
	const alikeBefore = copies
		.slice(
			0,
			copies.findIndex(({ id }) => id === section.id),
		)
		.filter(
			(copy) =>
				!copy.title?.trim() &&
				toldApart(chartName, copy, copies, words) === name,
		).length;
	return alikeBefore === 0 ? name : `${name} ${alikeBefore + 1}`;
};
