import { graphql } from "../../../generated";
import type {
	StateCategory as AnsweredCategory,
	OutlookReasonKind as AnsweredReasonKind,
	StaleReasonKind as AnsweredStaleKind,
	FlowItemClosedFieldsFragment,
	FlowItemFieldsFragment,
	FlowItemProgressFieldsFragment,
	ItemForecastFieldsFragment,
} from "../../../generated/graphql";
import type { IFeature } from "../../../models/Feature";
import { WhenForecast } from "../../../models/Forecasts/WhenForecast";
import type { IOutlookReason } from "../../../models/OutlookReason";
import type {
	IWorkItem,
	StaleReasonKind,
	StateCategory,
} from "../../../models/WorkItem";

/** What a list of items shows of each item. */
graphql(`
	fragment FlowItemFields on FlowItem {
		id
		referenceId
		name
		type
		state
		stateCategory
		url
		parentReferenceId
		isFeature
		isBlocked
		startedDate
		closedDate
		currentStateEnteredAt
		startedDay
		closedDay
		currentStateEnteredDay
		cycleTime
		workItemAge
		estimate {
			value
			displayValue
			unit
		}
		size
		owningUnitName
	}
`);

/** What a list of items still in progress shows besides, so that the other lists stay as small. */
graphql(`
	fragment FlowItemProgressFields on FlowItem {
		...FlowItemFields
		blockedSince
		staleness {
			isStale
			reasons {
				kind
				days
				stateName
			}
		}
		forecasts {
			...ItemForecastFields
		}
	}
`);

graphql(`
	fragment ItemForecastFields on ItemForecastAnswer {
		dates {
			percentile
			expectedDate
			beyondHorizon
			horizonYears
			filterApplied
			excludedSummary
		}
		unitsWithoutForecast
		outlookReasons {
			kind
			count
			names
			level
		}
	}
`);

/** What a list of closed items shows besides. */
graphql(`
	fragment FlowItemClosedFields on FlowItem {
		...FlowItemFields
		namedCycleTimes {
			definitionId
			days
			endDate
		}
		forecasts {
			...ItemForecastFields
		}
	}
`);

const staleKinds: Record<AnsweredStaleKind, StaleReasonKind> = {
	TIME_IN_STATE: "TimeInState",
	BLOCKED_DURATION: "BlockedDuration",
	TIME_IN_STATE_WHILE_BLOCKED: "TimeInStateWhileBlocked",
};

export const outlookReasonKinds: Record<
	AnsweredReasonKind,
	IOutlookReason["kind"]
> = {
	UNIT_HAS_NO_FORECAST: "TeamHasNoForecast",
	ITEM_HAS_NO_WORK_ITEMS: "ItemHasNoWorkItems",
	ITEM_HAS_NO_CHILDREN: "ItemHasNoChildren",
};

const stateCategories: Record<AnsweredCategory, StateCategory> = {
	UNKNOWN: "Unknown",
	TODO: "ToDo",
	DOING: "Doing",
	DONE: "Done",
};

const momentOf = (moment: string | null): Date | null =>
	moment ? new Date(moment) : null;

export const itemOf = ({
	parentReferenceId,
	isFeature,
	size,
	owningUnitName,
	...item
}: FlowItemFieldsFragment): IWorkItem &
	Partial<Pick<IFeature, "size" | "owningTeam">> => ({
	...item,
	stateCategory: stateCategories[item.stateCategory],
	parentWorkItemReference: parentReferenceId,
	// An item that has not started or closed has no date, and the lists test for null.
	startedDate: momentOf(item.startedDate) as Date,
	closedDate: momentOf(item.closedDate) as Date,
	currentStateEnteredAt: momentOf(item.currentStateEnteredAt),
	// A list takes a row for a Feature when it names an owner at all, so a Work Item must not have the field.
	...(isFeature && { size: size ?? 0, owningTeam: owningUnitName ?? "" }),
});

const forecastsOf = ({
	dates,
	unitsWithoutForecast,
	outlookReasons,
}: ItemForecastFieldsFragment): Pick<
	IFeature,
	"forecasts" | "teamsWithoutForecast" | "outlookReasons"
> => ({
	forecasts: dates.map(({ percentile, expectedDate, ...horizon }) =>
		WhenForecast.fromBackend({
			probability: percentile,
			expectedDate: new Date(expectedDate),
			...horizon,
			excludedSummary: horizon.excludedSummary ?? undefined,
		}),
	),
	teamsWithoutForecast: [...unitsWithoutForecast],
	outlookReasons: outlookReasons.map(({ kind, count, names, level }) => ({
		kind: outlookReasonKinds[kind],
		count,
		names: [...names],
		level,
	})),
});

export const itemInProgressOf = ({
	blockedSince,
	staleness,
	forecasts,
	...item
}: FlowItemProgressFieldsFragment): IWorkItem => ({
	...itemOf(item),
	blockedSince: blockedSince ?? undefined,
	isStale: staleness.isStale,
	staleReasons: staleness.reasons.map(({ kind, days, stateName }) => ({
		kind: staleKinds[kind],
		days,
		stateName: stateName ?? undefined,
	})),
	...(forecasts && forecastsOf(forecasts)),
});

export const closedItemOf = ({
	namedCycleTimes,
	forecasts,
	...item
}: FlowItemClosedFieldsFragment): IWorkItem => ({
	...itemOf(item),
	namedCycleTimes: namedCycleTimes.map(({ endDate, ...value }) => ({
		...value,
		endDate: new Date(endDate),
	})),
	...(forecasts && forecastsOf(forecasts)),
});
