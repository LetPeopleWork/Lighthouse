import type { InternalAxiosRequestConfig } from "axios";
import { beforeEach, expect, it, vi } from "vitest";
import type { IBoard } from "../../models/Boards/Board";
import type { IBoardInformation } from "../../models/Boards/BoardInformation";
import type { IWorkTrackingSystemConnection } from "../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../../services/Api/ApiError";
import { ConnectionsApi } from "./ConnectionsApi";

// Stands in for the server at the last step before the network, so the question and the reading of the answer are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

beforeEach(() => {
	server.mockReset();
});

const theServerAnswers = (data: unknown) =>
	server.mockImplementation((config: InternalAxiosRequestConfig) =>
		Promise.resolve({
			data: JSON.stringify({ data }),
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		}),
	);

const whatWasSent = (): {
	query: string;
	variables: Record<string, unknown>;
} => JSON.parse(server.mock.lastCall?.[0].data);

interface BoardsAndChoicesPort {
	getBoards(connectionId: number): Promise<IBoard[]>;
	getBoard(connectionId: number, boardId: string): Promise<IBoardInformation>;
	getConnectionChoices(): Promise<IWorkTrackingSystemConnection[]>;
	getConnections(): Promise<IWorkTrackingSystemConnection[]>;
}

const theModule = () => new ConnectionsApi() as unknown as BoardsAndChoicesPort;

const boards: IBoard[] = [
	{ id: "b-1", name: "Delivery" },
	{ id: "b-2", name: "Support" },
];

const settings: IBoardInformation = {
	dataRetrievalValue: "project = PAY",
	workItemTypes: ["User Story", "Bug"],
	toDoStates: ["New"],
	doingStates: ["Active", "Review"],
	doneStates: ["Closed"],
};

it("asks one connection for its boards and hands them on", async () => {
	theServerAnswers({ connection: { boards: { boards, refusal: null } } });

	await expect(theModule().getBoards(7)).resolves.toEqual(boards);

	expect(server).toHaveBeenCalledTimes(1);
	expect(Object.values(whatWasSent().variables)).toEqual([7]);
});

it("asks one connection for the settings of one board and hands them on", async () => {
	theServerAnswers({
		connection: { board: { board: settings, refusal: null } },
	});

	await expect(theModule().getBoard(7, "b-2")).resolves.toEqual(settings);

	expect(Object.values(whatWasSent().variables)).toEqual(
		expect.arrayContaining([7, "b-2"]),
	);
});

const refusals = [
	[
		"the tracker refuses",
		"board_table_refused",
		"ServiceNow refused to read the table 'vtb_board' with this account.",
	],
	[
		"the tracker has no boards",
		"NO_BOARDS",
		"This connection offers no boards.",
	],
] as const;

it.each(refusals)(
	"hands on the sentence of the server when %s",
	async (_, code, message) => {
		const refusal = { code, message, technicalDetails: null, field: null };

		theServerAnswers({ connection: { boards: { boards: null, refusal } } });
		const list = await theModule()
			.getBoards(7)
			.catch((error: unknown) => error);
		theServerAnswers({ connection: { board: { board: null, refusal } } });
		const one = await theModule()
			.getBoard(7, "b-2")
			.catch((error: unknown) => error);

		for (const failure of [list, one]) {
			expect(failure).toBeInstanceOf(ApiError);
			expect((failure as ApiError).message).toBe(message);
		}
	},
);

const noDefaults = {
	parentSourcesForLeafUnits: null,
	parentSourcesForUpperUnits: null,
	dependencyFieldForUpperUnits: null,
	sizeEstimateFieldForUpperUnits: null,
	featureOwnerFieldForUpperUnits: null,
	estimationForLeafUnits: null,
	estimationForUpperUnits: null,
};

const fields = [
	{
		id: 601,
		displayName: "Story Points",
		reference: "customfield_1",
		isPredefined: false,
	},
	{
		id: 603,
		displayName: "Flagged",
		reference: "flagged",
		isPredefined: true,
	},
];

const answeredPayments = {
	id: 11,
	name: "Payments",
	tracker: "JIRA",
	highestPlace: null,
	additionalFields: fields,
	defaults: {
		parentSourcesForLeafUnits: [
			{ kind: "ADDITIONAL_FIELD", additionalFieldId: 603 },
			{ kind: "TRACKER_PARENT", additionalFieldId: null },
		],
		parentSourcesForUpperUnits: [
			{ kind: "TRACKER_PARENT", additionalFieldId: null },
		],
		dependencyFieldForUpperUnits: 601,
		sizeEstimateFieldForUpperUnits: 603,
		featureOwnerFieldForUpperUnits: 601,
		estimationForLeafUnits: {
			additionalFieldId: 601,
			unit: "points",
			useNonNumericEstimation: false,
			estimationCategoryValues: [],
		},
		estimationForUpperUnits: {
			additionalFieldId: 603,
			unit: "size",
			useNonNumericEstimation: true,
			estimationCategoryValues: ["S", "M"],
		},
	},
	supportedDefaults: [
		"PARENT_SOURCES_FOR_LEAF_UNITS",
		"ESTIMATION_FOR_LEAF_UNITS",
		"PARENT_SOURCES_FOR_UPPER_UNITS",
		"DEPENDENCY_FIELD_FOR_UPPER_UNITS",
		"SIZE_ESTIMATE_FIELD_FOR_UPPER_UNITS",
		"FEATURE_OWNER_FIELD_FOR_UPPER_UNITS",
		"ESTIMATION_FOR_UPPER_UNITS",
	],
};

const answeredIdeas = {
	id: 12,
	name: "Ideas",
	tracker: "LINEAR",
	highestPlace: 2,
	additionalFields: [],
	defaults: noDefaults,
	supportedDefaults: [],
};

// What the unit forms read, under the names they read it by.
const whatAUnitFormReads = (connection: IWorkTrackingSystemConnection) => ({
	id: connection.id,
	name: connection.name,
	workTrackingSystem: connection.workTrackingSystem,
	highestFillablePlace: connection.highestFillablePlace,
	additionalFieldDefinitions: connection.additionalFieldDefinitions,
	defaults: connection.defaults,
	supportedDefaults: [...(connection.supportedDefaults ?? [])].sort(
		(one, other) => one.localeCompare(other),
	),
	query: connection.workTrackingSystemGetDataRetrievalDisplayName?.(),
});

const payments = {
	id: 11,
	name: "Payments",
	workTrackingSystem: "Jira",
	highestFillablePlace: null,
	additionalFieldDefinitions: fields,
	defaults: {
		parentOverrideForTeams: 603,
		parentOverrideForPortfolios: null,
		parentSourcesForTeams: [
			{ kind: "AdditionalField", additionalFieldDefinitionId: 603 },
			{ kind: "TrackerParent" },
		],
		parentSourcesForPortfolios: [{ kind: "TrackerParent" }],
		dependencyFieldForPortfolios: 601,
		sizeEstimateFieldForPortfolios: 603,
		featureOwnerFieldForPortfolios: 601,
		estimationForTeams: {
			additionalFieldDefinitionId: 601,
			unit: "points",
			useNonNumericEstimation: false,
			estimationCategoryValues: [],
		},
		estimationForPortfolios: {
			additionalFieldDefinitionId: 603,
			unit: "size",
			useNonNumericEstimation: true,
			estimationCategoryValues: ["S", "M"],
		},
	},
	supportedDefaults: [
		"dependencyFieldForPortfolios",
		"estimationForPortfolios",
		"estimationForTeams",
		"featureOwnerFieldForPortfolios",
		"parentOverrideForPortfolios",
		"parentOverrideForTeams",
		"sizeEstimateFieldForPortfolios",
	],
	query: "JQL Query",
};

const ideas = {
	id: 12,
	name: "Ideas",
	workTrackingSystem: "Linear",
	highestFillablePlace: 2,
	additionalFieldDefinitions: [],
	defaults: {
		parentOverrideForTeams: null,
		parentOverrideForPortfolios: null,
		parentSourcesForTeams: null,
		parentSourcesForPortfolios: null,
		dependencyFieldForPortfolios: null,
		sizeEstimateFieldForPortfolios: null,
		featureOwnerFieldForPortfolios: null,
		estimationForTeams: null,
		estimationForPortfolios: null,
	},
	supportedDefaults: [],
	query: "Linear Team",
};

it("reads the connections to choose from as the unit settings show them", async () => {
	theServerAnswers({ connectionChoices: [answeredPayments, answeredIdeas] });

	const choices = await theModule().getConnectionChoices();

	expect(server).toHaveBeenCalledTimes(1);
	expect(whatWasSent().query).toContain("connectionChoices");
	expect(choices.map(whatAUnitFormReads)).toEqual([payments, ideas]);
});

it("reads the list of connections with what a new unit and the overview need of it", async () => {
	const signIn = {
		method: "jira.oauth",
		needsReconnect: true,
		needsConsent: false,
	};
	theServerAnswers({
		connections: [
			{
				...answeredPayments,
				signIn,
				usedBy: { leafUnits: 1, upperUnits: 0 },
				writeBackMappings: [],
			},
		],
	});

	const [connection] = await theModule().getConnections();

	expect(whatWasSent().query).toContain("supportedDefaults");
	expect(whatAUnitFormReads(connection)).toEqual(payments);
	expect(connection.authenticationMethodKey).toBe("jira.oauth");
	expect(connection.requiresReconnect).toBe(true);
});
