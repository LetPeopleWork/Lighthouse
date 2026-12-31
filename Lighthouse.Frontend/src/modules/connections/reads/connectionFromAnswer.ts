import type {
	ConnectionChoicesQuery,
	ConnectionDefault,
	ConnectionQuery,
	ConnectionSecretState,
	ConnectionsQuery,
	GrantedRights,
	Tracker,
	TrackersQuery,
} from "../../../generated/graphql";
import type { ParentSourceEntry } from "../../../models/Common/ParentSourceEntry";
import type { TrackerTemplate } from "../../../models/WorkTracking/TrackerTemplate";
import {
	type ConnectionDefaultName,
	type IAuthenticationMethod,
	type IConnectionDefaults,
	type IEstimationDefault,
	type IWorkTrackingSystemConnection,
	type WorkItemRights,
	WorkTrackingSystemConnection,
	type WorkTrackingSystemType,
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

/**
 * A connection as the list, the mapping tab and a new unit read it. What only its edit page needs is not asked for.
 * A new unit and the overview also read the defaults and how far the tracker reaches.
 */
export type ListedConnection = NamedConnection &
	Required<
		Pick<
			IWorkTrackingSystemConnection,
			"usedBy" | "additionalFieldDefinitions" | "writeBackMappingDefinitions"
		>
	> &
	Partial<
		Pick<
			IWorkTrackingSystemConnection,
			"options" | "defaults" | "supportedDefaults" | "highestFillablePlace"
		>
	>;

/**
 * A connection as its edit page shows it, with the version a change to it has to name. The ways to sign in come with
 * it, because its tracker may no longer be offered for a new connection.
 */
export type StoredConnection = NamedConnection &
	Pick<IWorkTrackingSystemConnection, "options" | "grantedRights"> & {
		concurrencyToken: string;
		availableAuthenticationMethods: IAuthenticationMethod[];
	};

const TYPE_OF_TRACKER: Record<Tracker, WorkTrackingSystemType> = {
	AZURE_DEV_OPS: "AzureDevOps",
	JIRA: "Jira",
	LINEAR: "Linear",
	CSV: "Csv",
	SERVICE_NOW: "ServiceNow",
	KANBAN_AS_CODE: "KanbanAsCode",
};

const WORDS_OF_RIGHTS: Record<GrantedRights, WorkItemRights> = {
	READ: "Read",
	READ_AND_WRITE: "ReadAndWrite",
};

const STATE_OF_SECRET: Record<ConnectionSecretState, SecretState> = {
	STORED: SecretStates.Envelope,
	UNREADABLE: SecretStates.Unreadable,
};

const NAME_OF_DEFAULT: Record<ConnectionDefault, ConnectionDefaultName> = {
	PARENT_SOURCES_FOR_LEAF_UNITS: "parentOverrideForTeams",
	ESTIMATION_FOR_LEAF_UNITS: "estimationForTeams",
	PARENT_SOURCES_FOR_UPPER_UNITS: "parentOverrideForPortfolios",
	DEPENDENCY_FIELD_FOR_UPPER_UNITS: "dependencyFieldForPortfolios",
	SIZE_ESTIMATE_FIELD_FOR_UPPER_UNITS: "sizeEstimateFieldForPortfolios",
	FEATURE_OWNER_FIELD_FOR_UPPER_UNITS: "featureOwnerFieldForPortfolios",
	ESTIMATION_FOR_UPPER_UNITS: "estimationForPortfolios",
};

const TRACKER_OF_TYPE: Record<WorkTrackingSystemType, Tracker> = {
	AzureDevOps: "AZURE_DEV_OPS",
	Jira: "JIRA",
	Linear: "LINEAR",
	Csv: "CSV",
	ServiceNow: "SERVICE_NOW",
	KanbanAsCode: "KANBAN_AS_CODE",
};

type AnsweredChoice = ConnectionChoicesQuery["connectionChoices"][number];

type AnsweredDefaults = AnsweredChoice["defaults"];

const parentSourcesFromAnswer = (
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

// The one field a parent default also goes by: the first field of its list.
const firstFieldOf = (sources: ParentSourceEntry[] | null): number | null =>
	sources?.find((source) => source.kind === "AdditionalField")
		?.additionalFieldDefinitionId ?? null;

const estimationFromAnswer = (
	estimation: AnsweredDefaults["estimationForLeafUnits"],
): IEstimationDefault | null =>
	estimation && {
		additionalFieldDefinitionId: estimation.additionalFieldId,
		unit: estimation.unit,
		useNonNumericEstimation: estimation.useNonNumericEstimation,
		estimationCategoryValues: estimation.estimationCategoryValues,
	};

const defaultsFromAnswer = (
	defaults: AnsweredDefaults,
): IConnectionDefaults => {
	const leafSources = parentSourcesFromAnswer(
		defaults.parentSourcesForLeafUnits,
	);
	const upperSources = parentSourcesFromAnswer(
		defaults.parentSourcesForUpperUnits,
	);
	return {
		parentOverrideForTeams: firstFieldOf(leafSources),
		parentOverrideForPortfolios: firstFieldOf(upperSources),
		parentSourcesForTeams: leafSources,
		parentSourcesForPortfolios: upperSources,
		dependencyFieldForPortfolios: defaults.dependencyFieldForUpperUnits,
		sizeEstimateFieldForPortfolios: defaults.sizeEstimateFieldForUpperUnits,
		featureOwnerFieldForPortfolios: defaults.featureOwnerFieldForUpperUnits,
		estimationForTeams: estimationFromAnswer(defaults.estimationForLeafUnits),
		estimationForPortfolios: estimationFromAnswer(
			defaults.estimationForUpperUnits,
		),
	};
};

/** A connection with what the form of a unit reads of it. */
export const choiceFromAnswer = ({
	id,
	name,
	tracker,
	highestPlace,
	additionalFields,
	defaults,
	supportedDefaults,
}: AnsweredChoice): WorkTrackingSystemConnection & { id: number } =>
	Object.assign(
		new WorkTrackingSystemConnection({
			name,
			workTrackingSystem: TYPE_OF_TRACKER[tracker],
			options: [],
			additionalFieldDefinitions: additionalFields,
			defaults: defaultsFromAnswer(defaults),
			supportedDefaults: supportedDefaults.map(
				(supported) => NAME_OF_DEFAULT[supported],
			),
			highestFillablePlace: highestPlace,
		}),
		{ id },
	);

/** What a screen needs of a connection to show and change how it is mapped. */
export type MappedConnection = Omit<ListedConnection, "id"> &
	Pick<IWorkTrackingSystemConnection, "id">;

/** The listed connections as the form of a unit takes them. */
export const unitConnectionsOf = (
	connections: readonly ListedConnection[],
): IWorkTrackingSystemConnection[] =>
	connections.map(
		(connection) =>
			new WorkTrackingSystemConnection({
				...connection,
				options: connection.options ?? [],
			}),
	);

export const typeOfTracker = (tracker: Tracker): WorkTrackingSystemType =>
	TYPE_OF_TRACKER[tracker];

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
): ListedConnection =>
	Object.assign(
		choiceFromAnswer(connection),
		namedConnectionFromAnswer(connection),
		{
			usedBy: {
				teams: connection.usedBy.leafUnits,
				portfolios: connection.usedBy.upperUnits,
			},
			additionalFieldDefinitions: connection.additionalFields,
			writeBackMappingDefinitions:
				connection.writeBackMappings.map(mappingFromAnswer),
		},
	);

export const storedConnectionFromAnswer = (
	connection: NonNullable<ConnectionQuery["connection"]>,
): StoredConnection => ({
	...namedConnectionFromAnswer(connection),
	concurrencyToken: connection.version,
	availableAuthenticationMethods: connection.signIn.methods,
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
