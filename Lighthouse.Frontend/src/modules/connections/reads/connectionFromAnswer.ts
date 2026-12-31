import type {
	ConnectionQuery,
	ConnectionSecretState,
	ConnectionsQuery,
	GrantedRights,
	Tracker,
	TrackersQuery,
} from "../../../generated/graphql";
import type { TrackerTemplate } from "../../../models/WorkTracking/TrackerTemplate";
import type {
	IWorkTrackingSystemConnection,
	WorkItemRights,
	WorkTrackingSystemType,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	type SecretState,
	SecretStates,
} from "../../../models/WorkTracking/WorkTrackingSystemOption";
import { mappingFromAnswer } from "../mappings/writeBackMappingsOperations";

type NamedConnection = Pick<
	IWorkTrackingSystemConnection,
	| "name"
	| "workTrackingSystem"
	| "authenticationMethodKey"
	| "requiresReconnect"
	| "needsWriteConsent"
> & { id: number };

/** A connection as the list and the mapping tab show it. What only its edit page needs is not asked for. */
export type ListedConnection = NamedConnection &
	Required<
		Pick<
			IWorkTrackingSystemConnection,
			"usedBy" | "additionalFieldDefinitions" | "writeBackMappingDefinitions"
		>
	>;

/** A connection as its edit page shows it, with the version a change to it has to name. */
export type StoredConnection = NamedConnection &
	Pick<IWorkTrackingSystemConnection, "options" | "grantedRights"> & {
		concurrencyToken: string;
	};

const TYPE_OF_TRACKER: Record<Tracker, WorkTrackingSystemType> = {
	AZURE_DEV_OPS: "AzureDevOps",
	JIRA: "Jira",
	LINEAR: "Linear",
	CSV: "Csv",
	SERVICE_NOW: "ServiceNow",
};

const WORDS_OF_RIGHTS: Record<GrantedRights, WorkItemRights> = {
	READ: "Read",
	READ_AND_WRITE: "ReadAndWrite",
};

const STATE_OF_SECRET: Record<ConnectionSecretState, SecretState> = {
	STORED: SecretStates.Envelope,
	UNREADABLE: SecretStates.Unreadable,
};

const TRACKER_OF_TYPE: Record<WorkTrackingSystemType, Tracker> = {
	AzureDevOps: "AZURE_DEV_OPS",
	Jira: "JIRA",
	Linear: "LINEAR",
	Csv: "CSV",
	ServiceNow: "SERVICE_NOW",
};

/** What a screen needs of a connection to show and change how it is mapped. */
export type MappedConnection = Omit<ListedConnection, "id"> &
	Pick<IWorkTrackingSystemConnection, "id">;

export const trackerNamed = (type: WorkTrackingSystemType): Tracker =>
	TRACKER_OF_TYPE[type];

const namedConnectionFromAnswer = ({
	id,
	name,
	tracker,
	signIn,
}: Pick<
	ConnectionsQuery["connections"][number],
	"id" | "name" | "tracker" | "signIn"
>): NamedConnection => ({
	id,
	name,
	workTrackingSystem: TYPE_OF_TRACKER[tracker],
	authenticationMethodKey: signIn.method,
	requiresReconnect: signIn.needsReconnect,
	needsWriteConsent: signIn.needsConsent,
});

export const connectionFromAnswer = (
	connection: ConnectionsQuery["connections"][number],
): ListedConnection => ({
	...namedConnectionFromAnswer(connection),
	usedBy: {
		teams: connection.usedBy.leafUnits,
		portfolios: connection.usedBy.upperUnits,
	},
	additionalFieldDefinitions: connection.additionalFields,
	writeBackMappingDefinitions:
		connection.writeBackMappings.map(mappingFromAnswer),
});

export const storedConnectionFromAnswer = (
	connection: NonNullable<ConnectionQuery["connection"]>,
): StoredConnection => ({
	...namedConnectionFromAnswer(connection),
	concurrencyToken: connection.version,
	grantedRights:
		connection.signIn.grantedRights === null
			? undefined
			: WORDS_OF_RIGHTS[connection.signIn.grantedRights],
	options: connection.options.map(
		({ key, value, isOptional, secretState }) => ({
			key,
			value: value ?? "",
			// Only a secret comes without its value, because it never leaves the server.
			isSecret: value === null,
			isOptional,
			secretState: secretState === null ? null : STATE_OF_SECRET[secretState],
		}),
	),
});

export const trackerFromAnswer = ({
	tracker,
	name,
	highestPlace,
	signInMethods,
	options,
}: TrackersQuery["trackers"][number]): TrackerTemplate => ({
	name,
	workTrackingSystem: TYPE_OF_TRACKER[tracker],
	highestFillablePlace: highestPlace,
	availableAuthenticationMethods: signInMethods,
	options,
});
