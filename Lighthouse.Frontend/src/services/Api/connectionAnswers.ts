import type { ConnectionChoicesQuery, Tracker } from "../../generated/graphql";
import type { ParentSourceEntry } from "../../models/Common/ParentSourceEntry";
import type {
	IEstimationDefault,
	WorkTrackingSystemType,
} from "../../models/WorkTracking/WorkTrackingSystemConnection";

// Here and not in a module, because two modules need these: one importing the other's index would also load its hooks,
// and those reach back to the first through the API context.

const TRACKER_OF_TYPE: Record<WorkTrackingSystemType, Tracker> = {
	AzureDevOps: "AZURE_DEV_OPS",
	Jira: "JIRA",
	Linear: "LINEAR",
	Csv: "CSV",
	ServiceNow: "SERVICE_NOW",
	KanbanAsCode: "KANBAN_AS_CODE",
};

type AnsweredDefaults =
	ConnectionChoicesQuery["connectionChoices"][number]["defaults"];

export const trackerNamed = (type: WorkTrackingSystemType): Tracker =>
	TRACKER_OF_TYPE[type];

export const parentSourcesFromAnswer = (
	sources: AnsweredDefaults["parentSourcesForLeafUnits"],
): ParentSourceEntry[] | null =>
	sources?.map(
		({ kind, additionalFieldId }): ParentSourceEntry =>
			kind === "TRACKER_PARENT"
				? { kind: "TrackerParent" }
				: {
						kind: "AdditionalField",
						additionalFieldDefinitionId: additionalFieldId,
					},
	) ?? null;

export const estimationFromAnswer = (
	estimation: AnsweredDefaults["estimationForLeafUnits"],
): IEstimationDefault | null =>
	estimation && {
		additionalFieldDefinitionId: estimation.additionalFieldId,
		unit: estimation.unit,
		useNonNumericEstimation: estimation.useNonNumericEstimation,
		estimationCategoryValues: estimation.estimationCategoryValues,
	};
