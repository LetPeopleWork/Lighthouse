import type { InternalAxiosRequestConfig } from "axios";
import { beforeEach, expect, it, vi } from "vitest";
import type { IAdditionalFieldDefinition } from "../../models/WorkTracking/AdditionalFieldDefinition";
import {
	type IWriteBackMappingDefinition,
	WriteBackAppliesTo,
	WriteBackTargetValueType,
	WriteBackValueSource,
} from "../../models/WorkTracking/WriteBackMappingDefinition";
import {
	isStale,
	refusalOfASave,
} from "../../pages/Settings/Organization/savedOnItsOwn";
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

const whatWasSent = () => JSON.parse(server.mock.lastCall?.[0].data).variables;

type IConnectionAdditionalFields = {
	fields: IAdditionalFieldDefinition[];
	concurrencyToken: string;
};
type ISaveAdditionalFields = IConnectionAdditionalFields & {
	startUpdates: boolean;
};
type IConnectionWriteBackMappings = {
	mappings: IWriteBackMappingDefinition[];
	concurrencyToken: string;
};
type ISaveWriteBackMappings = IConnectionWriteBackMappings;

interface FieldsAndMappingsPort {
	getAdditionalFields(
		connectionId: number,
	): Promise<IConnectionAdditionalFields>;
	saveAdditionalFields(
		connectionId: number,
		save: ISaveAdditionalFields,
	): Promise<IConnectionAdditionalFields>;
	getWriteBackMappings(
		connectionId: number,
	): Promise<IConnectionWriteBackMappings>;
	saveWriteBackMappings(
		connectionId: number,
		appliesTo: WriteBackAppliesTo,
		save: ISaveWriteBackMappings,
	): Promise<IConnectionWriteBackMappings>;
}

const theModule = () =>
	new ConnectionsApi() as unknown as FieldsAndMappingsPort;

const storyPoints: IAdditionalFieldDefinition = {
	id: 601,
	displayName: "Story Points",
	reference: "customfield_1",
	isPredefined: false,
};

const theTrackersOwn: IAdditionalFieldDefinition = {
	id: 603,
	displayName: "Flagged",
	reference: "flagged",
	isPredefined: true,
};

const everyValueSource = [
	[WriteBackValueSource.WorkItemAgeCycleTime, "WORK_ITEM_AGE_CYCLE_TIME"],
	[WriteBackValueSource.FeatureSize, "FEATURE_SIZE"],
	[WriteBackValueSource.ForecastPercentile50, "FORECAST_PERCENTILE50"],
	[WriteBackValueSource.ForecastPercentile70, "FORECAST_PERCENTILE70"],
	[WriteBackValueSource.ForecastPercentile85, "FORECAST_PERCENTILE85"],
	[WriteBackValueSource.ForecastPercentile95, "FORECAST_PERCENTILE95"],
	[WriteBackValueSource.SleRisk, "SLE_RISK"],
	[
		WriteBackValueSource.ForecastedStartPercentile50,
		"FORECASTED_START_PERCENTILE50",
	],
	[
		WriteBackValueSource.ForecastedStartPercentile70,
		"FORECASTED_START_PERCENTILE70",
	],
	[
		WriteBackValueSource.ForecastedStartPercentile85,
		"FORECASTED_START_PERCENTILE85",
	],
	[
		WriteBackValueSource.ForecastedStartPercentile95,
		"FORECASTED_START_PERCENTILE95",
	],
] as const;

/** One mapping of each value, as the server answers them; every second one is written as text. */
const answeredMappings = (level: number) =>
	everyValueSource.map(([, valueSource], index) => ({
		id: 700 + index,
		level,
		valueSource,
		additionalFieldId: 601,
		targetValueType: index % 2 ? "FORMATTED_TEXT" : "DATE",
		dateFormat: index % 2 ? "yyyy-MM-dd" : null,
	}));

/** The same mappings as the form holds them. */
const shownMappings = (
	appliesTo: WriteBackAppliesTo,
): IWriteBackMappingDefinition[] =>
	everyValueSource.map(([valueSource], index) => ({
		id: 700 + index,
		appliesTo,
		valueSource,
		additionalFieldDefinitionId: 601,
		targetValueType:
			index % 2
				? WriteBackTargetValueType.FormattedText
				: WriteBackTargetValueType.Date,
		dateFormat: index % 2 ? "yyyy-MM-dd" : null,
	}));

it("reads the fields of a connection with the version a change has to name", async () => {
	theServerAnswers({
		connection: {
			id: 7,
			version: "v1",
			additionalFields: [storyPoints, theTrackersOwn],
		},
	});

	const read = await theModule().getAdditionalFields(7);

	expect(whatWasSent()).toEqual({ id: 7 });
	expect(read).toEqual({
		fields: [storyPoints, theTrackersOwn],
		concurrencyToken: "v1",
	});
});

it.each([
	["updating the units now", true],
	["leaving the units for later", false],
])(
	"saves the fields, a new one without an id, %s, and answers what is stored",
	async (_choice, startUpdates) => {
		const added = { id: 605, displayName: "Severity", reference: "cf_5" };
		theServerAnswers({
			saveAdditionalFields: {
				fields: [storyPoints, { ...added, isPredefined: false }],
				version: "v2",
				refusal: null,
			},
		});

		const saved = await theModule().saveAdditionalFields(7, {
			fields: [
				storyPoints,
				{ id: -1, displayName: "Severity", reference: "cf_5" },
				{ id: 0, displayName: "Team size", reference: "cf_6" },
			],
			concurrencyToken: "v1",
			startUpdates,
		});

		expect(whatWasSent()).toEqual({
			connectionId: 7,
			edit: {
				version: "v1",
				startUpdates,
				fields: [
					{
						id: 601,
						displayName: "Story Points",
						reference: "customfield_1",
					},
					{ displayName: "Severity", reference: "cf_5" },
					{ displayName: "Team size", reference: "cf_6" },
				],
			},
		});
		expect(saved).toEqual({
			fields: [storyPoints, { ...added, isPredefined: false }],
			concurrencyToken: "v2",
		});
	},
);

it("reads the mappings of both levels as the form knows them", async () => {
	theServerAnswers({
		connection: {
			id: 7,
			version: "v1",
			writeBackMappings: [...answeredMappings(1), ...answeredMappings(2)],
		},
	});

	const read = await theModule().getWriteBackMappings(7);

	expect(read).toEqual({
		mappings: [
			...shownMappings(WriteBackAppliesTo.Team),
			...shownMappings(WriteBackAppliesTo.Portfolio),
		],
		concurrencyToken: "v1",
	});
});

it.each([
	["the leaf level", WriteBackAppliesTo.Team, 1],
	["the level above", WriteBackAppliesTo.Portfolio, 2],
])(
	"saves the mappings of %s under its number, a new one without an id",
	async (_level, appliesTo, level) => {
		theServerAnswers({
			saveWriteBackMappings: {
				mappings: answeredMappings(level),
				version: "v2",
				refusal: null,
			},
		});
		const added = {
			...shownMappings(appliesTo)[0],
			id: 0,
			additionalFieldDefinitionId: 604,
		};

		const saved = await theModule().saveWriteBackMappings(7, appliesTo, {
			mappings: [...shownMappings(appliesTo), added],
			concurrencyToken: "v1",
		});

		const sent = whatWasSent();
		const asSent = answeredMappings(level).map(
			({ level: _, ...mapping }) => mapping,
		);
		const { id: _, ...theFirstWithoutItsId } = asSent[0];
		expect(sent).toEqual({
			connectionId: 7,
			level,
			edit: {
				version: "v1",
				mappings: [
					...asSent,
					{ ...theFirstWithoutItsId, additionalFieldId: 604 },
				],
			},
		});
		expect(saved).toEqual({
			mappings: shownMappings(appliesTo),
			concurrencyToken: "v2",
		});
	},
);

const OVER_THE_PLAN = "Not on your plan.";
const STALE = "Someone changed this meanwhile. Check the list and save again.";
const IN_USE =
	'"Story Points" cannot be removed. A write-back mapping writes to it. Nothing was saved.';
const UNKNOWN = "Jira does not know the field Severity.";

const saveTheFields = () =>
	theModule().saveAdditionalFields(7, {
		fields: [],
		concurrencyToken: "v1",
		startUpdates: true,
	});

const saveTheMappings = () =>
	theModule().saveWriteBackMappings(7, WriteBackAppliesTo.Team, {
		mappings: [],
		concurrencyToken: "v1",
	});

const theSaves = {
	saveAdditionalFields: saveTheFields,
	saveWriteBackMappings: saveTheMappings,
};

it.each([
	["saveAdditionalFields", "NOT_PREMIUM", "server words", OVER_THE_PLAN, false],
	["saveAdditionalFields", "FIELD_IN_USE", IN_USE, IN_USE, false],
	["saveAdditionalFields", "NOT_ACCEPTED", UNKNOWN, UNKNOWN, false],
	["saveAdditionalFields", "CHANGED_MEANWHILE", "server words", STALE, true],
	[
		"saveWriteBackMappings",
		"NOT_PREMIUM",
		"server words",
		OVER_THE_PLAN,
		false,
	],
	["saveWriteBackMappings", "NOT_ACCEPTED", UNKNOWN, UNKNOWN, false],
	["saveWriteBackMappings", "CHANGED_MEANWHILE", "server words", STALE, true],
] as const)(
	"fails %s refused with %s, so the page says the right thing and reads again only when outdated",
	async (change, reason, message, shown, outdated) => {
		theServerAnswers({
			[change]: {
				fields: null,
				mappings: null,
				version: null,
				refusal: { reason, message },
			},
		});

		const failure = await theSaves[change]().then(
			() => "saved",
			(error: unknown) => error,
		);

		expect({
			words: refusalOfASave(failure, OVER_THE_PLAN),
			outdated: isStale(failure),
		}).toEqual({ words: shown, outdated });
	},
);

it("lists each connection with what the mapping tab shows of it", async () => {
	theServerAnswers({
		connections: [
			{
				id: 7,
				name: "Payments",
				tracker: "JIRA",
				signIn: {
					method: "jira.cloud",
					needsReconnect: false,
					needsConsent: false,
				},
				usedBy: {
					levels: [
						{ level: 1, unitCount: 2 },
						{ level: 2, unitCount: 1 },
					],
				},
				additionalFields: [storyPoints],
				writeBackMappings: answeredMappings(2),
				highestPlace: null,
				defaults: {
					parentSourcesForLeafUnits: null,
					parentSourcesForNonLeafUnits: null,
					dependencyFieldForNonLeafUnits: null,
					sizeEstimateFieldForNonLeafUnits: null,
					featureOwnerFieldForNonLeafUnits: null,
					estimationForLeafUnits: null,
					estimationForNonLeafUnits: null,
				},
				supportedDefaults: [],
			},
		],
	});

	const [listed] = await new ConnectionsApi().getConnections();

	expect(listed).toMatchObject({
		id: 7,
		usedBy: {
			levels: [
				{ level: 1, unitCount: 2 },
				{ level: 2, unitCount: 1 },
			],
		},
		additionalFieldDefinitions: [storyPoints],
		writeBackMappingDefinitions: shownMappings(WriteBackAppliesTo.Portfolio),
	});
});
