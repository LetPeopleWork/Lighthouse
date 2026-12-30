import type { ConnectionsQuery, Tracker } from "../../../generated/graphql";
import type {
	IWorkTrackingSystemConnection,
	WorkTrackingSystemType,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";

/** A connection as the list shows it. What only its edit page needs is not asked for. */
export type ListedConnection = Pick<
	IWorkTrackingSystemConnection,
	| "name"
	| "workTrackingSystem"
	| "authenticationMethodKey"
	| "requiresReconnect"
	| "needsWriteConsent"
> & { id: number };

const TYPE_OF_TRACKER: Record<Tracker, WorkTrackingSystemType> = {
	AZURE_DEV_OPS: "AzureDevOps",
	JIRA: "Jira",
	LINEAR: "Linear",
	CSV: "Csv",
	SERVICE_NOW: "ServiceNow",
};

export const connectionFromAnswer = ({
	id,
	name,
	tracker,
	signIn,
}: ConnectionsQuery["connections"][number]): ListedConnection => ({
	id,
	name,
	workTrackingSystem: TYPE_OF_TRACKER[tracker],
	authenticationMethodKey: signIn.method,
	requiresReconnect: signIn.needsReconnect,
	needsWriteConsent: signIn.needsConsent,
});
