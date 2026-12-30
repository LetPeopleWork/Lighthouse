import type { ChartSettings } from "../../../../components/Common/Charts/chartSettings";
import type { StateCategory } from "../../../../models/WorkItem";

/** The settings of a section as the server answers and takes them, under its names and values. */
export type StoredChartSettings = Readonly<{
	sleLine?: boolean | null;
	percentileLines?: number[] | null;
	hideOutliers?: boolean | null;
	namedCycleTime?: number | null;
	ageLinesFrom?: string | null;
	background?: string | null;
	sizeAgainst?: string | null;
	states?: string[] | null;
	filtered?: boolean | null;
	wipLimitLine?: boolean | null;
	trendLine?: boolean | null;
	percentilesOf?: string | null;
	horizonDays?: number | null;
	metric?: string | null;
}>;

/** The settings each chart has in a report; a chart without an entry has a title only. */
export const settingsOfEachChart: Readonly<
	Record<string, readonly (keyof StoredChartSettings)[]>
> = {
	"cycle-time-scatterplot": [
		"sleLine",
		"percentileLines",
		"hideOutliers",
		"namedCycleTime",
	],
	"work-item-aging": [
		"sleLine",
		"percentileLines",
		"ageLinesFrom",
		"background",
	],
	"feature-size": ["percentileLines", "sizeAgainst", "states"],
	throughput: ["filtered"],
	"predictability-score": ["filtered"],
	"throughput-process-behaviour": ["filtered"],
	"work-in-progress-over-time": ["wipLimitLine"],
	"cumulative-flow": ["trendLine"],
	"time-per-state": ["namedCycleTime"],
	"percentiles-over-time": ["percentilesOf"],
	"within-sle-over-time": ["horizonDays"],
	"process-behaviour-over-time": ["metric"],
};

export const PERCENTILES_OFFERED = [50, 70, 85, 95] as const;

type Held = Required<ChartSettings>;

const ageSources: Record<string, Held["ageLinesFrom"]> = {
	"cycle-time": "cycleTime",
	"work-item-age": "workItemAge",
};
const backgrounds: Record<string, Held["background"]> = {
	off: "off",
	"pace-percentiles": "pace",
};
const sizeAxes: Record<string, Held["sizeAgainst"]> = {
	estimate: "estimation",
	"cycle-time": "cycleTime",
	"closed-date": "closedDate",
};
export const statesByName: Record<string, StateCategory> = {
	"to-do": "ToDo",
	doing: "Doing",
	done: "Done",
};

export const percentileSubjects: Record<string, Held["percentilesOf"]> = {
	"work-item-age": "age",
	"cycle-time-30": 30,
	"cycle-time-60": 60,
	"cycle-time-90": 90,
};

export const measures: Record<string, Held["metric"]> = {
	throughput: "Throughput",
	"work-item-age": "WorkItemAge",
	"work-in-progress": "Wip",
	"cycle-time": "CycleTime",
	arrivals: "Arrivals",
	"feature-size": "FeatureSize",
};

const storedNameIn = <Value>(table: Record<string, Value>, held: Value) =>
	Object.keys(table).find((name) => table[name] === held);

/** The members that are set, so that an unset one is never sent or handed to a chart. */
const onlySet = <T extends object>(members: T): Partial<T> =>
	Object.fromEntries(
		Object.entries(members).filter(([, value]) => value != null),
	) as Partial<T>;

/** What a chart is told to show, from the stored settings of its section. */
export const chartSettingsOf = (
	stored: StoredChartSettings | null | undefined,
): ChartSettings => {
	const {
		sleLine,
		percentileLines,
		hideOutliers,
		namedCycleTime,
		ageLinesFrom,
		background,
		sizeAgainst,
		states,
		filtered,
		wipLimitLine,
		trendLine,
		percentilesOf,
		horizonDays,
		metric,
	} = stored ?? {};
	return onlySet({
		sleLine,
		percentileLines:
			percentileLines &&
			Object.fromEntries(
				PERCENTILES_OFFERED.map((line) => [
					line,
					percentileLines.includes(line),
				]),
			),
		hideOutliers,
		namedCycleTime,
		filtered,
		wipLimitLine,
		trendLine,
		percentilesOf: percentileSubjects[percentilesOf ?? ""],
		horizonDays: horizonDays as Held["horizonDays"] | null | undefined,
		metric: measures[metric ?? ""],
		ageLinesFrom: ageSources[ageLinesFrom ?? ""],
		background: backgrounds[background ?? ""],
		sizeAgainst: sizeAxes[sizeAgainst ?? ""],
		states:
			states &&
			(Object.fromEntries(
				Object.entries(statesByName).map(([name, state]) => [
					state,
					states.includes(name),
				]),
			) as Held["states"]),
	}) as ChartSettings;
};

/** The settings as they are stored, from what a chart is told to show. */
export const storedSettingsOf = ({
	percentileLines,
	ageLinesFrom,
	background,
	sizeAgainst,
	states,
	percentilesOf,
	metric,
	...asTheyAre
}: ChartSettings): StoredChartSettings =>
	onlySet({
		...asTheyAre,
		percentileLines:
			percentileLines &&
			PERCENTILES_OFFERED.filter((line) => percentileLines[line]),
		ageLinesFrom: ageLinesFrom && storedNameIn(ageSources, ageLinesFrom),
		background: background && storedNameIn(backgrounds, background),
		sizeAgainst: sizeAgainst && storedNameIn(sizeAxes, sizeAgainst),
		percentilesOf:
			percentilesOf && storedNameIn(percentileSubjects, percentilesOf),
		metric: metric && storedNameIn(measures, metric),
		states:
			states &&
			Object.keys(statesByName).filter((name) => states[statesByName[name]]),
	});
