import type { InternalAxiosRequestConfig } from "axios";
import { expect, it, vi } from "vitest";
import type { EnteredConnection } from "../../models/WorkTracking/EnteredConnection";
import { ConnectionsApi } from "./ConnectionsApi";

// Stands in for the server at the last step before the network, so the question and the reading of the answer are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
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

const theAnswerToASave = {
	connection: { id: 9, version: "v2" },
	refusal: null,
};

const whatWasEntered: EnteredConnection = {
	id: null,
	name: "Checkout",
	workTrackingSystem: "Jira",
	authenticationMethodKey: "jira.cloud",
	options: [
		{
			key: "Token",
			value: "typed",
			isSecret: true,
			isOptional: false,
			secretState: "Envelope",
		},
	],
};

const theOptionsSent = [
	{ key: "Token", value: "typed", isSecret: true, isOptional: false },
];

it.each([
	["AzureDevOps", "AZURE_DEV_OPS"],
	["Jira", "JIRA"],
	["Linear", "LINEAR"],
	["Csv", "CSV"],
	["ServiceNow", "SERVICE_NOW"],
] as const)(
	"creates a connection to %s with what was entered",
	async (workTrackingSystem, tracker) => {
		theServerAnswers({ createConnection: theAnswerToASave });

		const saved = await new ConnectionsApi().saveConnection({
			...whatWasEntered,
			workTrackingSystem,
		});

		expect(whatWasSent()).toEqual({
			connection: {
				name: "Checkout",
				tracker,
				signInMethod: "jira.cloud",
				options: theOptionsSent,
			},
		});
		expect(saved).toEqual({ id: 9, concurrencyToken: "v2" });
	},
);

it("changes the connection that has an id, from the version the form shows", async () => {
	theServerAnswers({ editConnection: theAnswerToASave });

	await new ConnectionsApi().saveConnection({
		...whatWasEntered,
		id: 7,
		concurrencyToken: "v1",
	});

	expect(whatWasSent()).toEqual({
		id: 7,
		edit: {
			name: "Checkout",
			signInMethod: "jira.cloud",
			options: theOptionsSent,
			version: "v1",
		},
	});
});

it.each([
	["a new connection", 0, null],
	["a stored connection, whose secret the server fills in", 7, 7],
])("checks %s with what was entered", async (_which, id, sentId) => {
	theServerAnswers({
		checkConnection: {
			code: "valid",
			message: "",
			technicalDetails: null,
			field: null,
		},
	});

	await new ConnectionsApi().checkConnection({ ...whatWasEntered, id });

	expect(whatWasSent()).toEqual({
		connection: {
			id: sentId,
			tracker: "JIRA",
			signInMethod: "jira.cloud",
			options: theOptionsSent,
		},
	});
});

it.each([
	["READ", "Read"],
	[null, undefined],
])(
	"asks for one connection by its id and reads the rights %s of its sign-in",
	async (grantedRights, shown) => {
		theServerAnswers({
			connection: {
				id: 7,
				name: "Checkout",
				tracker: "JIRA",
				version: "v1",
				signIn: {
					method: "jira.oauth",
					grantedRights,
					needsReconnect: false,
					needsConsent: false,
					methods: [],
				},
				options: [],
			},
		});

		const connection = await new ConnectionsApi().getConnection(7);

		expect(whatWasSent()).toEqual({ id: 7 });
		expect(connection?.grantedRights).toBe(shown);
	},
);

const theWaysToSignIn = [
	{
		key: "ado.oauth",
		displayName: "Azure DevOps (OAuth)",
		isPremium: true,
		options: [
			{
				key: "Url",
				displayName: "Organization URL",
				isSecret: false,
				isOptional: false,
				isAddress: true,
			},
		],
	},
];

it("reads a stored connection in the words of the form, a secret without its value and with whether it can still be read", async () => {
	theServerAnswers({
		connection: {
			id: 7,
			name: "Checkout",
			tracker: "AZURE_DEV_OPS",
			version: "v1",
			signIn: {
				method: "ado.oauth",
				grantedRights: "READ_AND_WRITE",
				needsReconnect: true,
				needsConsent: false,
				methods: theWaysToSignIn,
			},
			options: [
				{
					key: "Url",
					value: "https://x.test",
					isOptional: false,
					secretState: null,
				},
				{
					key: "Old",
					value: null,
					isOptional: true,
					secretState: "UNREADABLE",
				},
				{ key: "New", value: null, isOptional: false, secretState: "STORED" },
			],
		},
	});

	expect(await new ConnectionsApi().getConnection(7)).toEqual({
		id: 7,
		name: "Checkout",
		workTrackingSystem: "AzureDevOps",
		concurrencyToken: "v1",
		authenticationMethodKey: "ado.oauth",
		grantedRights: "ReadAndWrite",
		availableAuthenticationMethods: theWaysToSignIn,
		requiresReconnect: true,
		needsWriteConsent: false,
		options: [
			{
				key: "Url",
				value: "https://x.test",
				isSecret: false,
				isOptional: false,
				secretState: null,
			},
			{
				key: "Old",
				value: "",
				isSecret: true,
				isOptional: true,
				secretState: "Unreadable",
			},
			{
				key: "New",
				value: "",
				isSecret: true,
				isOptional: false,
				secretState: "Envelope",
			},
		],
	});
});

it("sends nothing for an edit of which it does not know the version", async () => {
	await expect(
		new ConnectionsApi().saveConnection({
			id: 7,
			name: "Checkout",
			workTrackingSystem: "Jira",
			authenticationMethodKey: "jira.cloud",
			options: [],
		}),
	).rejects.toThrow("Reload the page, then try again.");
	expect(server).not.toHaveBeenCalled();
});

it.each([
	["CHANGED_MEANWHILE", 409],
	["SECRET_NEEDED", 400],
	["NOT_ACCEPTED", 400],
])(
	"fails with the server's sentence when a save is refused with %s",
	async (reason, code) => {
		theServerAnswers({
			createConnection: {
				connection: null,
				refusal: { reason, message: "Why it was refused." },
			},
		});

		await expect(
			new ConnectionsApi().saveConnection({
				id: null,
				name: "Checkout",
				workTrackingSystem: "Jira",
				authenticationMethodKey: "jira.cloud",
				options: [],
			}),
		).rejects.toMatchObject({
			code,
			message: "Why it was refused.",
			problemCode: reason,
		});
	},
);
