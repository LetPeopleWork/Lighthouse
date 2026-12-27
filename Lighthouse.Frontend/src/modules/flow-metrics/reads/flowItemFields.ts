import { graphql } from "../../../generated";
import type {
	StateCategory as AnsweredCategory,
	FlowItemFieldsFragment,
} from "../../../generated/graphql";
import type { IFeature } from "../../../models/Feature";
import type { IWorkItem, StateCategory } from "../../../models/WorkItem";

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
