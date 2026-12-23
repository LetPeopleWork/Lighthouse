import type { APIRequestContext } from "@playwright/test";
import { TestConfig } from "../../../playwright.config";

type WorkTrackingSystemOption = {
	key: string;
	value: string;
	isSecret: boolean;
	isOptional?: boolean;
};

export type AdditionalFieldDefinitions = {
	id: number;
	reference: string;
	displayName: string;
};

export async function createAzureDevOpsConnection(
	api: APIRequestContext,
	connectionName: string,
): Promise<{ id: number; name: string }> {
	const options: WorkTrackingSystemOption[] = [];
	options.push(
		{
			key: "Azure DevOps Url",
			value: "https://dev.azure.com/letpeoplework",
			isSecret: false,
		},
		{
			key: "Personal Access Token",
			value: TestConfig.AzureDevOpsToken,
			isSecret: true,
		},
		{
			key: "Request Timeout In Seconds",
			value: "100",
			isSecret: false,
			isOptional: true,
		},
	);

	const additionalFieldDefinitions: AdditionalFieldDefinitions[] = [
		{
			id: 0,
			reference: "System.AreaPath",
			displayName: "Area Path",
		},
	];

	return createWorkTrackingSystemConnection(api, {
		name: connectionName,
		workTrackingSystem: "AzureDevOps",
		authenticationMethodKey: "ado.pat",
		options: options,
		additionalFieldDefinitions: additionalFieldDefinitions,
	});
}

const JIRA_ADDITIONAL_FIELDS: AdditionalFieldDefinitions[] = [
	{
		id: 0,
		reference: "fixVersions",
		displayName: "Fix Versions",
	},
	{
		id: 0,
		reference: "Size Estimate",
		displayName: "Story Points",
	},
];

export async function createJiraConnection(
	api: APIRequestContext,
	connectionName: string,
	additionalFieldDefinitions: AdditionalFieldDefinitions[] = JIRA_ADDITIONAL_FIELDS,
): Promise<{ id: number; name: string }> {
	const options: WorkTrackingSystemOption[] = [];
	options.push(
		{
			key: "Jira Url",
			value: "https://letpeoplework.atlassian.net",
			isSecret: false,
		},
		{
			key: "Username",
			value: "atlassian.pushchair@huser-berta.com",
			isSecret: false,
		},
		{
			key: "Api Token",
			value: TestConfig.JiraToken,
			isSecret: true,
		},
		{
			key: "Request Timeout In Seconds",
			value: "100",
			isSecret: false,
			isOptional: true,
		},
	);

	return createWorkTrackingSystemConnection(api, {
		name: connectionName,
		workTrackingSystem: "Jira",
		authenticationMethodKey: "jira.cloud",
		options: options,
		additionalFieldDefinitions: additionalFieldDefinitions,
	});
}

/** A Linear connection that is only listed, never read from, so its key is a placeholder. */
export async function createLinearConnection(
	api: APIRequestContext,
	connectionName: string,
): Promise<{ id: number; name: string }> {
	return createWorkTrackingSystemConnection(api, {
		name: connectionName,
		workTrackingSystem: "Linear",
		authenticationMethodKey: "linear.apikey",
		options: [
			{
				key: "ApiKey",
				value: "lin_api_demoplaceholderkey0000000000",
				isSecret: true,
			},
		],
		additionalFieldDefinitions: [],
	});
}

async function createWorkTrackingSystemConnection(
	api: APIRequestContext,
	workTrackingSystemConnectionData: {
		name: string;
		workTrackingSystem: string;
		authenticationMethodKey: string;
		options: WorkTrackingSystemOption[];
		additionalFieldDefinitions: AdditionalFieldDefinitions[];
	},
): Promise<{ id: number; name: string }> {
	const response = await api.post("/api/latest/worktrackingsystemconnections", {
		data: {
			id: 0,
			name: workTrackingSystemConnectionData.name,
			workTrackingSystem: workTrackingSystemConnectionData.workTrackingSystem,
			authenticationMethodKey:
				workTrackingSystemConnectionData.authenticationMethodKey,
			options: workTrackingSystemConnectionData.options,
			additionalFieldDefinitions:
				workTrackingSystemConnectionData.additionalFieldDefinitions,
		},
	});

	return response.json();
}

export async function deleteWorkTrackingSystemConnection(
	api: APIRequestContext,
	workTrackingSystemConnectionId: number,
) {
	await api.delete(
		`/api/latest/WorkTrackingSystemConnections/${workTrackingSystemConnectionId}`,
	);
}

export async function findWorkTrackingSystemConnectionId(
	api: APIRequestContext,
	workTrackingSystemConnectionName: string,
): Promise<number> {
	const response = await api.get("/api/latest/worktrackingsystemconnections");
	const workTrackingSystems: { id: number; name: string }[] =
		await response.json();

	const connection = workTrackingSystems.find(
		(system) => system.name === workTrackingSystemConnectionName,
	);
	if (!connection) {
		throw new Error(
			`No connection named ${workTrackingSystemConnectionName} exists; create it before looking up its id.`,
		);
	}
	return connection.id;
}

export async function deleteWorkTrackingSystemConnectionByName(
	api: APIRequestContext,
	workTrackingSystemConnectionName: string,
) {
	const response = await api.get("/api/latest/worktrackingsystemconnections");
	const workTrackingSystems = await response.json();

	const systemToDelete = workTrackingSystems.find(
		(system: { name: string }) =>
			system.name === workTrackingSystemConnectionName,
	);
	if (systemToDelete) {
		await deleteWorkTrackingSystemConnection(api, systemToDelete.id);
	}
}

/** Creates a second connection of the same tracker kind, with the same options as the existing one. */
export async function duplicateConnection(
	api: APIRequestContext,
	connectionId: number,
	newName: string,
): Promise<{ id: number; name: string }> {
	const source = await (
		await api.get(`/api/latest/worktrackingsystemconnections/${connectionId}`)
	).json();

	const response = await api.post("/api/latest/worktrackingsystemconnections", {
		data: {
			...source,
			id: 0,
			name: newName,
			additionalFieldDefinitions: (source.additionalFieldDefinitions ?? []).map(
				(field: AdditionalFieldDefinitions) => ({ ...field, id: 0 }),
			),
		},
	});

	return response.json();
}
