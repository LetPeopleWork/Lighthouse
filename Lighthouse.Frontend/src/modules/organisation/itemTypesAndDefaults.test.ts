import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { createElement, type ReactElement, type ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import CreateConnectionWizard from "../../components/Common/Connection/CreateConnectionWizard";
import { pageFreshQueryKey } from "../../hooks/pageFreshQueryKey";
import {
	WorkTrackingSystemConnection,
	type WorkTrackingSystemType,
} from "../../models/WorkTracking/WorkTrackingSystemConnection";
import ConnectionMappingPanel from "../../pages/Settings/Organization/ConnectionMappingPanel";
import {
	ApiServiceContext,
	getApiServices,
} from "../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../services/TerminologyContext";

// Stands in for the server at the last step before the network, so the question and the reading of the answer are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock("../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => vi.fn(),
}));

interface Sent {
	query: string;
	variables: Record<string, unknown>;
}

const CONNECTION = 4;
const COULD_NOT_SAVE = "Could not save. Try again.";

const aLevel = (level: number, unitSingular: string, itemSingular: string) => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural: `${unitSingular}s`,
	itemSingular,
	itemPlural: `${itemSingular}s`,
	unitCount: 1,
});

const levels = [
	aLevel(1, "Squad", "Task"),
	aLevel(2, "Tribe", "Epic"),
	aLevel(3, "Program", "Change"),
];

const noDefaults = {
	parentSources: null,
	estimation: null,
	dependencyField: null,
	sizeEstimateField: null,
	featureOwnerField: null,
};

const mapping = {
	connectionId: CONNECTION,
	usesItemTypes: true,
	version: "mapping-7",
	levels: [
		{
			level: 1,
			unitCount: 2,
			writesBack: true,
			types: [
				{ name: "Story", onBothLevels: false },
				{ name: "Bug", onBothLevels: false },
			],
			defaultsVersion: null,
			offeredDefaults: ["PARENT_SOURCES", "ESTIMATION"],
			defaults: noDefaults,
		},
		{
			level: 2,
			unitCount: 1,
			writesBack: true,
			types: [{ name: "Epic", onBothLevels: false }],
			defaultsVersion: "11111111-1111-1111-1111-111111111111",
			offeredDefaults: [
				"PARENT_SOURCES",
				"ESTIMATION",
				"DEPENDENCY_FIELD",
				"SIZE_ESTIMATE_FIELD",
				"FEATURE_OWNER_FIELD",
			],
			defaults: {
				parentSources: [
					{ kind: "ADDITIONAL_FIELD", additionalFieldId: 601 },
					{ kind: "TRACKER_PARENT", additionalFieldId: null },
				],
				estimation: {
					additionalFieldId: 602,
					unit: "size",
					useNonNumericEstimation: true,
					estimationCategoryValues: ["S", "M"],
				},
				dependencyField: null,
				sizeEstimateField: 602,
				featureOwnerField: null,
			},
		},
		{
			level: 3,
			unitCount: 0,
			writesBack: false,
			types: [{ name: "Initiative", onBothLevels: false }],
			defaultsVersion: null,
			offeredDefaults: ["PARENT_SOURCES", "ESTIMATION"],
			defaults: noDefaults,
		},
	],
};

const CHANGE =
	/\b(addItemType|removeItemType|setStartingTypes|saveLevelDefaults)\b/;

const asked: Sent[] = [];
const restAsked: string[] = [];
let readsFail = false;
let usesItemTypes = true;
let refusal: { reason: string; message: string } | null = null;

const connectionAnswer = {
	id: CONNECTION,
	version: "22222222-2222-2222-2222-222222222222",
	additionalFields: [
		{ id: 601, displayName: "Caused by", reference: "c1", isPredefined: false },
		{ id: 602, displayName: "Points", reference: "c2", isPredefined: false },
	],
	writeBackMappings: [],
};

const readAnswers: Record<string, unknown> = {
	terminology: [],
	levels,
	connection: connectionAnswer,
	mappingReaders: [{ level: 1, number: 11, name: "Falcon" }],
	itemTypeProposals: [
		{ level: 1, types: ["Story", "Bug"] },
		{ level: 2, types: ["Epic"] },
	],
};

const answerTo = ({ query }: Sent) => {
	const change = CHANGE.exec(query)?.[1];
	if (change) {
		return { data: { [change]: { refusal } } };
	}
	if (/\bconnectionMapping\b/.test(query) && !readsFail) {
		return { data: { connectionMapping: { ...mapping, usesItemTypes } } };
	}
	const read = Object.keys(readAnswers).find((field) =>
		new RegExp(`\\{\\s*${field}\\b`).test(query),
	);
	return read
		? { data: { [read]: readAnswers[read] } }
		: { errors: [{ message: "Unexpected Execution Error" }] };
};

const restAnswers: Record<string, unknown> = {
	"/license": { hasLicense: true, isValid: true, canUsePremiumFeatures: true },
	"/authorization/my-summary": {
		isRbacEnabled: true,
		isSystemAdmin: true,
		canCreateTeam: true,
		canCreatePortfolio: true,
	},
};

beforeEach(() => {
	asked.length = 0;
	restAsked.length = 0;
	readsFail = false;
	usesItemTypes = true;
	refusal = null;
	vi.spyOn(console, "error").mockImplementation(() => {});
	server.mockImplementation((config: InternalAxiosRequestConfig) => {
		const url = config.url ?? "";
		const answer = {
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		};
		if (url === "/graphql") {
			const sent: Sent = JSON.parse(config.data);
			asked.push(sent);
			return Promise.resolve({
				...answer,
				data: JSON.stringify(answerTo(sent)),
			});
		}
		restAsked.push(url);
		return restAnswers[url]
			? Promise.resolve({ ...answer, data: JSON.stringify(restAnswers[url]) })
			: Promise.reject(
					new AxiosError("Not found", "ERR_BAD_REQUEST", config, null, {
						...answer,
						status: 404,
						data: "",
					}),
				);
	});
});

const sentFor = (field: string) =>
	asked
		.filter(({ query }) => new RegExp(`\\b${field}\\b`).test(query))
		.map(({ variables }) => variables);

const askedOverRest = () =>
	restAsked.filter((url) => url.startsWith("/connection-mappings"));

const show = (screenShown: ReactElement) => {
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	const wrapper = ({ children }: { children?: ReactNode }) =>
		createElement(
			QueryClientProvider,
			{ client: queryClient },
			createElement(
				ApiServiceContext.Provider,
				{ value: getApiServices() },
				createElement(
					TerminologyProvider,
					null,
					createElement(MemoryRouter, null, children),
				),
			),
		);
	render(screenShown, { wrapper });
	return queryClient;
};

const showTheMappingOf = (tracker: WorkTrackingSystemType) =>
	show(
		createElement(ConnectionMappingPanel, {
			connection: {
				id: CONNECTION,
				name: "Prod",
				workTrackingSystem: tracker,
				authenticationMethodKey: "",
				additionalFieldDefinitions: [],
				writeBackMappingDefinitions: [],
				usedBy: { levels: [] },
			},
			sources: [],
		}),
	);

const click = (name: string | RegExp) =>
	fireEvent.click(screen.getByRole("button", { name }));

const chipOf = async (type: string) =>
	(await screen.findByText(type)).closest(".MuiChip-root") as HTMLElement;

const remove = (chip: HTMLElement) =>
	fireEvent.click(within(chip).getByTestId("CancelIcon"));

const defaultsOf = async (unit: string) =>
	within(await screen.findByRole("region", { name: `${unit} level defaults` }));

describe("the mapping of a connection", () => {
	it("shows the types and only the defaults each level offers, kept as long as before", async () => {
		const queryClient = showTheMappingOf("Jira");

		const ofTheTribes = await defaultsOf("Tribe");
		await ofTheTribes.findByText("Caused by, Parent");
		expect(ofTheTribes.getByText("Points (size)")).toBeInTheDocument();
		expect(ofTheTribes.getByText("Points")).toBeInTheDocument();
		expect(ofTheTribes.getAllByText("None")).toHaveLength(2);
		const ofTheSquads = await defaultsOf("Squad");
		expect(ofTheSquads.getAllByText("Edit")).toHaveLength(2);
		expect(await chipOf("Initiative")).toBeInTheDocument();
		// The third level writes nothing back.
		expect(screen.getAllByText("Write-back")).toHaveLength(2);
		const kept = queryClient.getQueryCache().find({
			queryKey: pageFreshQueryKey(["connection-mapping", CONNECTION]),
		});
		expect(kept?.observers[0]?.options.staleTime).toBe(
			Number.POSITIVE_INFINITY,
		);
		expect(kept?.options.gcTime ?? 5 * 60 * 1000).toBe(5 * 60 * 1000);
		expect(askedOverRest()).toEqual([]);
	});

	it("is said not to be readable, and is shown once it can be read", async () => {
		readsFail = true;
		showTheMappingOf("Jira");

		await screen.findByText("Could not load the mapping.");
		expect(sentFor("connectionMapping")).toHaveLength(1);
		readsFail = false;
		click("Try again");

		expect(await chipOf("Story")).toBeInTheDocument();
	});

	it("is left out because the server says the tracker uses no item types, whatever its name", async () => {
		usesItemTypes = false;
		showTheMappingOf("Jira");
		await screen.findByText("Jira does not use types; nothing to map.");

		usesItemTypes = true;
		showTheMappingOf("Linear");
		expect(await chipOf("Story")).toBeInTheDocument();
	});
});

const refusals = [
	["when it is accepted", null],
	[
		"when it is refused",
		{ reason: "CHANGED_MEANWHILE", message: "It changed since you looked." },
	],
] as const;

describe("changing the types of a level", () => {
	it.each(refusals)(
		"adds a type and reads the mapping again %s",
		async (_, answered) => {
			refusal = answered;
			showTheMappingOf("Jira");
			await chipOf("Story");

			fireEvent.click(screen.getAllByRole("button", { name: "+ Add type" })[1]);
			fireEvent.change(screen.getByLabelText("Type"), {
				target: { value: "Theme" },
			});
			click("Add");

			await (answered
				? screen.findByText(COULD_NOT_SAVE)
				: waitFor(() => expect(screen.queryByRole("dialog")).toBeNull()));
			expect(sentFor("addItemType")).toEqual([
				{
					connectionId: CONNECTION,
					level: 2,
					type: "Theme",
					version: "mapping-7",
				},
			]);
			await waitFor(() => expect(sentFor("connectionMapping")).toHaveLength(2));
			expect(askedOverRest()).toEqual([]);
		},
	);

	it.each(refusals)(
		"removes a type for the units it named and reads the mapping again %s",
		async (_, answered) => {
			refusal = answered;
			showTheMappingOf("Jira");

			remove(await chipOf("Story"));
			await screen.findByText("Falcon");
			click("Remove");

			await (answered
				? screen.findByText(COULD_NOT_SAVE)
				: waitFor(() => expect(screen.queryByRole("dialog")).toBeNull()));
			const named = { connectionId: CONNECTION, level: 1, type: "Story" };
			expect(sentFor("removeItemType")).toEqual([
				{
					...named,
					version: "mapping-7",
					confirmedUnits: [{ level: 1, number: 11 }],
				},
			]);
			expect(sentFor("mappingReaders")[0]).toEqual(named);
			// A refused removal also asks again who reads the type, since that may be what changed.
			await waitFor(() =>
				expect(sentFor("mappingReaders")).toHaveLength(answered ? 2 : 1),
			);
			await waitFor(() => expect(sentFor("connectionMapping")).toHaveLength(2));
		},
	);
});

const TRIBES_VERSION = mapping.levels[1].defaultsVersion;

describe("saving a default of a level", () => {
	it.each([
		{
			setting: "Parent sources",
			answer: "Save and update",
			sent: {
				version: TRIBES_VERSION,
				startUpdates: true,
				parentSources: [
					{ kind: "ADDITIONAL_FIELD", additionalFieldId: 601 },
					{ kind: "TRACKER_PARENT" },
				],
			},
		},
		{
			setting: "Estimation",
			answer: "Save",
			sent: {
				version: TRIBES_VERSION,
				estimation: {
					additionalFieldId: 602,
					unit: "size",
					useNonNumericEstimation: true,
					estimationCategoryValues: ["S", "M"],
				},
			},
		},
		{
			setting: "Dependency",
			answer: "Save only",
			sent: {
				version: TRIBES_VERSION,
				startUpdates: false,
				dependencyField: null,
			},
		},
	])(
		"sends only $setting, with the version it was read at",
		async ({ setting, answer, sent }) => {
			showTheMappingOf("Jira");
			const ofTheTribes = await defaultsOf("Tribe");

			fireEvent.click(
				ofTheTribes.getByRole("button", { name: `Edit ${setting}` }),
			);
			fireEvent.click(ofTheTribes.getByRole("button", { name: "Save" }));
			fireEvent.click(
				within(await screen.findByRole("dialog")).getByRole("button", {
					name: answer,
				}),
			);

			await waitFor(() => expect(sentFor("saveLevelDefaults")).toHaveLength(1));
			const [variables] = sentFor("saveLevelDefaults");
			expect(variables).toMatchObject({
				connectionId: CONNECTION,
				level: 2,
				edit: sent,
			});
			// A setting sent along as null would be cleared.
			expect(new Set(Object.keys(variables.edit as object))).toEqual(
				new Set([...Object.keys(sent), "startUpdates"]),
			);
			await waitFor(() => expect(sentFor("connectionMapping")).toHaveLength(2));
			expect(askedOverRest()).toEqual([]);
		},
	);

	it.each([
		[
			{ reason: "CHANGED_MEANWHILE", message: "The server's own words." },
			"Someone changed this meanwhile. Reload to see the current value.",
		],
		[
			{
				reason: "NOT_ACCEPTED",
				message: "The Squads level's Estimation default names no field.",
			},
			"The Squads level's Estimation default names no field.",
		],
	])(
		"keeps the edit open with the reason at its field when refused: %s",
		async (answered, shown) => {
			refusal = answered;
			showTheMappingOf("Jira");
			const ofTheSquads = await defaultsOf("Squad");

			fireEvent.click(
				ofTheSquads.getByRole("button", { name: "Edit Estimation" }),
			);
			fireEvent.click(ofTheSquads.getByRole("button", { name: "Save" }));
			fireEvent.click(
				within(await screen.findByRole("dialog")).getByRole("button", {
					name: "Save",
				}),
			);

			expect(await ofTheSquads.findByText(shown)).toBeInTheDocument();
			expect(
				ofTheSquads.getByRole("button", { name: "Cancel", hidden: true }),
			).toBeInTheDocument();
		},
	);
});

const jira = new WorkTrackingSystemConnection({
	id: 0,
	name: "Jira",
	workTrackingSystem: "Jira",
	options: [],
	authenticationMethodKey: "token",
	availableAuthenticationMethods: [
		{
			key: "token",
			displayName: "Access token",
			options: [
				{
					key: "AccessToken",
					displayName: "Access Token",
					isSecret: true,
					isOptional: false,
				},
			],
		},
	],
	additionalFieldDefinitions: [],
});

describe("creating a connection", () => {
	it.each([
		["finishes once the chosen types are stored", null],
		[
			"says why when the chosen types are refused",
			{ reason: "CHANGED_MEANWHILE", message: "Types are stored already." },
		],
	])(
		"proposes the types of the tracker, creates the connection first, and %s",
		async (_, answered) => {
			refusal = answered;
			const onComplete = vi.fn();
			let storedBeforeTheConnection: unknown[] = ["not created"];
			const saveConnection = () => {
				storedBeforeTheConnection = sentFor("setStartingTypes");
				return Promise.resolve({ id: 7 });
			};
			show(
				createElement(CreateConnectionWizard, {
					trackers: { status: "ready", trackers: [jira] },
					validateConnection: () => Promise.resolve({ isValid: true }),
					saveConnection,
					onDraftDeleted: vi.fn(),
					onCancel: vi.fn(),
					onComplete,
				}),
			);
			click(/Jira/);
			fireEvent.change(await screen.findByLabelText("Access Token"), {
				target: { value: "t" },
			});
			click("Next");

			remove(await chipOf("Bug"));
			await waitFor(() =>
				expect(screen.getByRole("button", { name: "Next" })).toBeEnabled(),
			);
			click("Next");
			fireEvent.change(await screen.findByLabelText("Connection Name"), {
				target: { value: "Jira prod" },
			});
			click("Create");

			await (answered
				? screen.findByText(
						"Could not save the connection: Types are stored already.",
					)
				: waitFor(() => expect(onComplete).toHaveBeenCalledTimes(1)));
			expect(onComplete).toHaveBeenCalledTimes(answered ? 0 : 1);
			expect(storedBeforeTheConnection).toEqual([]);
			expect(sentFor("itemTypeProposals")).toEqual([{ tracker: "JIRA" }]);
			expect(sentFor("setStartingTypes")).toEqual([
				{
					connectionId: 7,
					levels: [
						{ level: 1, types: ["Story"] },
						{ level: 2, types: ["Epic"] },
					],
				},
			]);
			expect(askedOverRest()).toEqual([]);
		},
	);
});
