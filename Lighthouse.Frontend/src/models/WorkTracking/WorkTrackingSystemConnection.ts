import type { ParentSourceEntry } from "../Common/ParentSourceEntry";
import type { IAdditionalFieldDefinition } from "./AdditionalFieldDefinition";
import type { IWorkTrackingSystemOption } from "./WorkTrackingSystemOption";
import type { IWriteBackMappingDefinition } from "./WriteBackMappingDefinition";

export type WorkTrackingSystemType =
	"Jira" | "AzureDevOps" | "Linear" | "Csv" | "ServiceNow" | "KanbanAsCode";

export const AuthenticationMethodKeys = {
	AzureDevOpsPat: "ado.pat",
	JiraCloud: "jira.cloud",
	JiraDataCenter: "jira.datacenter",
	JiraScopedToken: "jira.scopedtoken",
	JiraOAuth: "jira.oauth",
	LinearApiKey: "linear.apikey",
	ServiceNowBasic: "servicenow.basic",
	KanbanAsCodeOpen: "kanbanascode.open",
	KanbanAsCodeToken: "kanbanascode.token",
	KanbanAsCodeFolder: "kanbanascode.folder",
	None: "none",
} as const;

export type AuthenticationMethodKey =
	(typeof AuthenticationMethodKeys)[keyof typeof AuthenticationMethodKeys];

export interface IAuthenticationMethodOption {
	key: string;
	displayName: string;
	isSecret: boolean;
	isOptional: boolean;
	isAddress?: boolean;
}

export interface IAuthenticationMethod {
	key: string;
	displayName: string;
	options: IAuthenticationMethodOption[];
	isPremium?: boolean;
}

export const ConnectionDefaultNames = [
	"parentOverrideForTeams",
	"estimationForTeams",
	"parentOverrideForPortfolios",
	"dependencyFieldForPortfolios",
	"sizeEstimateFieldForPortfolios",
	"featureOwnerFieldForPortfolios",
	"estimationForPortfolios",
] as const;

export type ConnectionDefaultName = (typeof ConnectionDefaultNames)[number];

export interface IUnitsOnLevel {
	level: number;
	unitCount: number;
}

/** How many units read through a connection, for each level that has any, the lowest first. Absent means nobody does. */
export interface IConnectionUsage {
	levels: readonly IUnitsOnLevel[];
}

export const isConnectionDefaultName = (
	name: string,
): name is ConnectionDefaultName =>
	(ConnectionDefaultNames as readonly string[]).includes(name);

const EstimationDefaultNames = [
	"estimationForTeams",
	"estimationForPortfolios",
] as const satisfies readonly ConnectionDefaultName[];

export type EstimationDefaultName = (typeof EstimationDefaultNames)[number];

export type FieldDefaultName = Exclude<
	ConnectionDefaultName,
	EstimationDefaultName
>;

export const isEstimationDefaultName = (
	name: ConnectionDefaultName,
): name is EstimationDefaultName =>
	(EstimationDefaultNames as readonly string[]).includes(name);

/** How the owners following an Estimation default estimate their items, as one bundle. */
export interface IEstimationDefault {
	additionalFieldDefinitionId: number | null;
	unit: string | null;
	useNonNumericEstimation: boolean;
	estimationCategoryValues: string[];
}

/**
 * The parent default of Teams and of Portfolios is read and written as an ordered list under these names.
 * The default's old name still carries the first field as a number on a read, and a save leaves it out.
 */
export const ParentSourcesListOfDefault = {
	parentOverrideForTeams: "parentSourcesForTeams",
	parentOverrideForPortfolios: "parentSourcesForPortfolios",
} as const;

export type ParentSourcesDefaultName = keyof typeof ParentSourcesListOfDefault;

export type ParentSourcesListName =
	(typeof ParentSourcesListOfDefault)[ParentSourcesDefaultName];

/**
 * The Additional Field each default points at, by id, the whole bundle for an Estimation default, and the
 * ordered list for a parent default; null or absent means no default is set.
 */
export type IConnectionDefaults = Partial<
	Record<FieldDefaultName, number | null> &
		Record<EstimationDefaultName, IEstimationDefault | null> &
		Record<ParentSourcesListName, readonly ParentSourceEntry[] | null>
>;

/** What a connection's sign-in may do with work items in the tracker, as the server recorded it. */
export type WorkItemRights = "Read" | "ReadAndWrite";

export interface IWorkTrackingSystemConnection {
	workTrackingSystemGetDataRetrievalDisplayName(): string;
	id: number | null;
	name: string;
	workTrackingSystem: WorkTrackingSystemType;
	options: IWorkTrackingSystemOption[];
	authenticationMethodKey: string;
	authenticationMethodDisplayName?: string;
	availableAuthenticationMethods?: IAuthenticationMethod[];
	additionalFieldDefinitions: IAdditionalFieldDefinition[];
	/** Left out of an update, which keeps what is stored: mappings are saved per level on their own. */
	writeBackMappingDefinitions?: IWriteBackMappingDefinition[];
	requiresReconnect?: boolean;
	grantedRights?: WorkItemRights;
	needsWriteConsent?: boolean;
	concurrencyToken?: string;
	usedBy?: IConnectionUsage;
	defaults?: IConnectionDefaults;
	supportedDefaults?: ConnectionDefaultName[];
	/** The place of the highest level the connection's tracker fills; null or absent means every level. */
	highestFillablePlace?: number | null;
}

export interface IConnectionAdditionalFields {
	fields: IAdditionalFieldDefinition[];
	concurrencyToken: string;
}

export interface ISaveAdditionalFields extends IConnectionAdditionalFields {
	startUpdates: boolean;
}

/** A connection's write-back mappings and the connection version a change to them has to name. */
export interface IConnectionWriteBackMappings {
	mappings: IWriteBackMappingDefinition[];
	concurrencyToken: string;
}

/** The whole wanted list of one level and the version it was read at. */
export type ISaveWriteBackMappings = IConnectionWriteBackMappings;

export class WorkTrackingSystemConnection
	implements IWorkTrackingSystemConnection
{
	id: number | null;
	name: string;
	workTrackingSystem: WorkTrackingSystemType;
	options: IWorkTrackingSystemOption[];
	authenticationMethodKey: string;
	authenticationMethodDisplayName?: string;
	availableAuthenticationMethods?: IAuthenticationMethod[];
	additionalFieldDefinitions: IAdditionalFieldDefinition[];
	writeBackMappingDefinitions?: IWriteBackMappingDefinition[];
	requiresReconnect?: boolean;
	grantedRights?: WorkItemRights;
	needsWriteConsent?: boolean;
	concurrencyToken?: string;
	usedBy?: IConnectionUsage;
	defaults?: IConnectionDefaults;
	supportedDefaults?: ConnectionDefaultName[];
	highestFillablePlace?: number | null;

	constructor(data: {
		name: string;
		workTrackingSystem: WorkTrackingSystemType;
		options: IWorkTrackingSystemOption[];
		id?: number | null;
		authenticationMethodKey?: string;
		authenticationMethodDisplayName?: string;
		availableAuthenticationMethods?: IAuthenticationMethod[];
		additionalFieldDefinitions?: IAdditionalFieldDefinition[];
		writeBackMappingDefinitions?: IWriteBackMappingDefinition[];
		requiresReconnect?: boolean;
		grantedRights?: WorkItemRights;
		needsWriteConsent?: boolean;
		concurrencyToken?: string;
		usedBy?: IConnectionUsage;
		defaults?: IConnectionDefaults;
		supportedDefaults?: ConnectionDefaultName[];
		highestFillablePlace?: number | null;
	}) {
		this.id = data.id ?? null;
		this.name = data.name;
		this.workTrackingSystem = data.workTrackingSystem;
		this.options = data.options;
		this.authenticationMethodKey = data.authenticationMethodKey ?? "";
		this.authenticationMethodDisplayName = data.authenticationMethodDisplayName;
		this.availableAuthenticationMethods = data.availableAuthenticationMethods;
		this.additionalFieldDefinitions = data.additionalFieldDefinitions ?? [];
		this.writeBackMappingDefinitions = data.writeBackMappingDefinitions ?? [];
		this.requiresReconnect = data.requiresReconnect;
		this.grantedRights = data.grantedRights;
		this.needsWriteConsent = data.needsWriteConsent;
		this.concurrencyToken = data.concurrencyToken;
		this.usedBy = data.usedBy;
		this.defaults = data.defaults;
		this.supportedDefaults = data.supportedDefaults;
		this.highestFillablePlace = data.highestFillablePlace;
	}

	workTrackingSystemGetDataRetrievalDisplayName(): string {
		switch (this.workTrackingSystem) {
			case "Jira":
				return "JQL Query";
			case "AzureDevOps":
				return "WIQL Query";
			case "Linear":
				return "Linear Team";
			case "Csv":
				return "CSV File Content";
			case "ServiceNow":
				return "ServiceNow Query";
			case "KanbanAsCode":
				return "Workflow file";
			default:
				return "Query";
		}
	}
}
