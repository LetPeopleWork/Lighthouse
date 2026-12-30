import type { IFeature } from "../../../models/Feature";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import {
	type IWorkItem,
	namedCycleTimeValueOf,
} from "../../../models/WorkItem";
import type { SleRiskColumnDescriptor } from "../../../utils/charts/sleRisk";
import { calculateHistoricalAge } from "../../../utils/date/age";
import { formatLocalDate } from "../../../utils/date/localDate";
import {
	CANNOT_FORECAST_SHORT,
	cannotBeForecast,
} from "../../../utils/forecast/cannotForecast";

export type Compared = "numbers" | "dates" | "text";

/** An item with what only a list asks the server for. */
export type ListItem = IWorkItem & {
	readonly tags?: readonly string[];
	readonly additionalFieldValues?: readonly {
		readonly definitionId: number;
		readonly value: string | null;
	}[];
};

/** A column of a list: what it sorts an item by and what it says about it. */
export interface ListColumn {
	readonly id: string;
	readonly header: string;
	readonly valueOf: (item: ListItem) => number | string | null;
	readonly textOf: (item: ListItem) => string;
	/** What the column holds; an additional field has none, and its values tell. */
	readonly compares?: Compared;
}

export interface ListColumnWords {
	readonly getTerm: (key: string) => string;
	/** The unit's additional fields; one that is not among them was deleted. */
	readonly fields: readonly { readonly id: number; readonly name: string }[];
	/** Whether the names of the fields could not be read; then none counts as deleted. */
	readonly fieldsFailed?: boolean;
	readonly sleRisk?: SleRiskColumnDescriptor;
}

export type ServerDate = Date | string | null | undefined;

// The rows come straight from the server's JSON, so a date may still be a string, and a date the
// item does not have arrives as null or as the epoch.
export const asLocalDay = (value: ServerDate): string => {
	if (value === null || value === undefined) return "";
	const date = new Date(value);
	return date.getTime() > 0 ? formatLocalDate(date) : "";
};

const isFinished = (row: IWorkItem): boolean => row.stateCategory === "Done";

// Matches how the server counts work in progress: started on or before the day, and not closed
// on or before it. Days are yyyy-MM-dd, so they compare as text.
const underWayOn = (row: IWorkItem, day: string): boolean =>
	row.startedDay != null &&
	row.startedDay <= day &&
	(row.closedDay == null || row.closedDay > day);

// Only an item under way has an age: the server reports 0 for one not started yet, which would
// read as brand new. On a past day an item finished since may still have been under way.
export const ageOf = (row: IWorkItem, ageOn?: Date): number | null => {
	if (ageOn === undefined) {
		return row.stateCategory === "Doing" ? row.workItemAge : null;
	}
	return underWayOn(row, formatLocalDate(ageOn))
		? calculateHistoricalAge(row, ageOn)
		: null;
};

export const cycleTimeOf = (row: IWorkItem): number | null =>
	isFinished(row) ? row.cycleTime : null;

// An item the named cycle time has no value for has not passed through both of its states.
export const namedCycleTimeOf = (
	row: IWorkItem,
	definitionId: number,
): number | null => namedCycleTimeValueOf(row, definitionId)?.days ?? null;

type Column = Omit<ListColumn, "id">;

const textColumn = (
	header: string,
	textOf: (item: ListItem) => string,
): Column => ({ header, textOf, valueOf: (item) => textOf(item) || null });

const builtInText = (
	header: string,
	textOf: (item: ListItem) => string,
): Column => ({ ...textColumn(header, textOf), compares: "text" });

const momentOf = (value: ServerDate): number | null =>
	asLocalDay(value) === "" ? null : new Date(value as Date | string).getTime();

/** Says the day, and is ordered by the moment, so two items of one day keep their order. */
const dateColumn = (
	header: string,
	dateOf: (item: ListItem) => ServerDate,
): Column => ({
	header,
	valueOf: (item) => momentOf(dateOf(item)),
	textOf: (item) => asLocalDay(dateOf(item)),
	compares: "dates",
});

const numberColumn = (
	header: string,
	numberFor: (item: ListItem) => number | null,
): Column => ({
	header,
	compares: "numbers",
	valueOf: numberFor,
	textOf: (item) => String(numberFor(item) ?? ""),
});

const featureOf = (item: ListItem) => item as ListItem & Partial<IFeature>;

/** The date of the highest probability, the most careful one that is forecast. */
const forecastOf = (item: ListItem) =>
	[...(featureOf(item).forecasts ?? [])].sort(
		(one, other) => other.probability - one.probability,
	)[0];

const cannotSay = (item: ListItem): boolean =>
	cannotBeForecast({
		teamsWithoutForecast: featureOf(item).teamsWithoutForecast,
		outlookReasons: featureOf(item).outlookReasons,
	});

const forecastColumn = (): Column => ({
	header: "Forecast",
	compares: "dates",
	valueOf: (item) =>
		cannotSay(item) ? null : momentOf(forecastOf(item)?.expectedDate),
	textOf: (item) => {
		if (cannotSay(item)) return CANNOT_FORECAST_SHORT;
		const forecast = forecastOf(item);
		const day = asLocalDay(forecast?.expectedDate);
		return day === "" ? "" : `${day} (${forecast.probability}%)`;
	},
});

const builtIn: Readonly<Record<string, (words: ListColumnWords) => Column>> = {
	id: () => builtInText("ID", (item) => item.referenceId),
	name: () => builtInText("Name", (item) => item.name),
	type: () => builtInText("Type", (item) => item.type),
	state: () => builtInText("State", (item) => item.state),
	tags: () => builtInText("Tags", (item) => item.tags?.join(", ") ?? ""),
	parent: () => builtInText("Parent", (item) => item.parentWorkItemReference),
	estimate: () => ({
		header: "Estimate",
		compares: "numbers",
		valueOf: (item) => item.estimate?.value ?? null,
		textOf: (item) => item.estimate?.displayValue ?? "",
	}),
	startedDate: () => dateColumn("Started", (item) => item.startedDate),
	closedDate: () => dateColumn("Closed", (item) => item.closedDate),
	cycleTime: ({ getTerm }) =>
		numberColumn(getTerm(TERMINOLOGY_KEYS.CYCLE_TIME), cycleTimeOf),
	workItemAge: ({ getTerm }) =>
		numberColumn(getTerm(TERMINOLOGY_KEYS.WORK_ITEM_AGE), (item) =>
			ageOf(item),
		),
	sleRisk: ({ getTerm, sleRisk }) => ({
		header: sleRisk?.headerName ?? `${getTerm(TERMINOLOGY_KEYS.SLE)} Risk`,
		compares: "numbers",
		valueOf: (item) => sleRisk?.riskFor(item) ?? null,
		textOf: (item) => sleRisk?.labelFor(item) ?? "",
	}),
	blockedSince: ({ getTerm }) =>
		dateColumn(
			`${getTerm(TERMINOLOGY_KEYS.BLOCKED)} since`,
			(item) => item.blockedSince,
		),
	size: () => numberColumn("Size", (item) => featureOf(item).size ?? null),
	forecasts: forecastColumn,
};

const FIELD_PREFIX = "field:";

/** The column of an additional field of the unit's own. */
export const fieldColumnIdOf = (definitionId: number): string =>
	`${FIELD_PREFIX}${definitionId}`;

export const isFieldColumn = (id: string): boolean =>
	id.startsWith(FIELD_PREFIX);

const fieldColumn = (
	id: string,
	{ fields, fieldsFailed }: ListColumnWords,
): Column | undefined => {
	const definitionId = Number(id.slice(FIELD_PREFIX.length));
	const name = fields.find((field) => field.id === definitionId)?.name;
	const header = name ?? (fieldsFailed ? "Could not load." : undefined);
	if (header === undefined) return undefined;
	return textColumn(
		header,
		(item) =>
			item.additionalFieldValues?.find(
				(value) => value.definitionId === definitionId,
			)?.value ?? "",
	);
};

/** The columns asked for, in that order, without those that no longer exist or are not known here. */
export const listColumnsOf = (
	ids: readonly string[],
	words: ListColumnWords,
): ListColumn[] =>
	ids.flatMap((id) => {
		const column = isFieldColumn(id)
			? fieldColumn(id, words)
			: builtIn[id]?.(words);
		return column ? [{ id, ...column }] : [];
	});
