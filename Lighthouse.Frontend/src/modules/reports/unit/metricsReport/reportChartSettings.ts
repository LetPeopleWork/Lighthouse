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
	} = stored ?? {};
	return onlySet({
		sleLine,
		percentileLines:
			percentileLines &&
			Object.fromEntries(percentileLines.map((line) => [line, true])),
		hideOutliers,
		namedCycleTime,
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
		states:
			states &&
			Object.keys(statesByName).filter((name) => states[statesByName[name]]),
	});
