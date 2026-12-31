import { describe, expect, it } from "vitest";
import type { IAuthenticationMethod } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { IWorkTrackingSystemOption } from "../../../models/WorkTracking/WorkTrackingSystemOption";
import {
	fieldsOfNewConnection,
	fieldsOfStoredConnection,
	hasAdditionalFields,
	isFilledIn,
	judgeConnectionForm,
	oauthCallbackUrl,
	placeholderOf,
	signInWordsOf,
	stagesFor,
	withValue,
} from "./connectionFormRules";

const LOADED = "https://tracker.example.com";
const ANOTHER = "https://other.example.com";

const theAddressField = (key: string) => ({
	key,
	displayName: "Address",
	isSecret: false,
	isOptional: false,
	isAddress: true,
});

const aMethod = (
	key: string,
	addressKey: string | null,
	secretKey: string,
	secretName: string,
): IAuthenticationMethod => ({
	key,
	displayName: `Signs in with ${key}`,
	options: [
		...(addressKey === null ? [] : [theAddressField(addressKey)]),
		{
			key: secretKey,
			displayName: secretName,
			isSecret: true,
			isOptional: false,
		},
	],
});

const jiraCloud = aMethod("jira.cloud", "Jira Url", "Api Token", "API Token");
const jiraOAuth = aMethod(
	"jira.oauth",
	"Jira Url",
	"oauth.clientSecret",
	"Client Secret",
);

/** The form of a stored connection that shows this address and in which this secret was typed. */
const theForm = (
	method: IAuthenticationMethod,
	address: string,
	typedSecret = "",
) => ({
	name: "Payments",
	method,
	options: method.options.map((option) => ({
		key: option.key,
		value: option.isSecret ? typedSecret : address,
		isSecret: option.isSecret,
		isOptional: option.isOptional,
	})),
	loaded: { methodKey: method.key, address: LOADED },
});

describe("a connection form whose address may have changed", () => {
	it.each([
		[
			"Jira Cloud",
			"The address changed. Enter the API Token again.",
			jiraCloud,
		],
		[
			"Jira Data Center",
			"The address changed. Enter the Personal Access Token again.",
			aMethod(
				"jira.datacenter",
				"Jira Url",
				"Api Token",
				"Personal Access Token",
			),
		],
		[
			"Azure DevOps",
			"The address changed. Enter the Personal Access Token again.",
			aMethod(
				"ado.pat",
				"Azure DevOps Url",
				"Personal Access Token",
				"Personal Access Token",
			),
		],
		[
			"ServiceNow",
			"The address changed. Enter the Password again.",
			aMethod("servicenow.basic", "Instance Url", "Password", "Password"),
		],
		[
			"a scoped Jira token",
			"The address changed. Enter the Scoped Access Token again.",
			aMethod(
				"jira.scopedtoken",
				"Jira Url",
				"Api Token",
				"Scoped Access Token",
			),
		],
		[
			"a tracker with a word of its own",
			"The address changed. Enter the Harbour Pass again.",
			aMethod("harbour.pass", "Harbour Url", "Pass", "Harbour Pass"),
		],
	])(
		'for %s, another address says "%s" and cannot be saved until it is typed',
		(_tracker, note, method) => {
			expect(judgeConnectionForm(theForm(method, ANOTHER))).toEqual({
				canSave: false,
				addressNote: note,
			});
			expect(judgeConnectionForm(theForm(method, ANOTHER, "typed"))).toEqual({
				canSave: true,
			});
		},
	);

	it("asks for the secret while the address differs in any character, and for nothing once the old address is back", () => {
		const asked = {
			canSave: false,
			addressNote: "The address changed. Enter the API Token again.",
		};

		expect(
			[LOADED, ANOTHER, `${LOADED}/`, LOADED].map((address) =>
				judgeConnectionForm(theForm(jiraCloud, address)),
			),
		).toEqual([{ canSave: true }, asked, asked, { canSave: true }]);
	});

	it('for a connection that signs in with OAuth, another address says "Saving signs this connection out. Sign in again after saving." and asks for no secret', () => {
		expect(
			[LOADED, ANOTHER, LOADED].map((address) =>
				judgeConnectionForm(theForm(jiraOAuth, address)),
			),
		).toEqual([
			{ canSave: true },
			{
				canSave: true,
				addressNote:
					"Saving signs this connection out. Sign in again after saving.",
			},
			{ canSave: true },
		]);
	});

	it("another way to sign in at the same address needs its own secret", () => {
		const switchedTo = (typedSecret: string) => ({
			...theForm(jiraCloud, LOADED, typedSecret),
			loaded: { methodKey: "jira.datacenter", address: LOADED },
		});

		expect(judgeConnectionForm(switchedTo(""))).toEqual({ canSave: false });
		expect(judgeConnectionForm(switchedTo("typed"))).toEqual({ canSave: true });
	});

	it("a connection being created has no earlier address, so nothing is said to have changed", () => {
		const { loaded: _, ...beingCreated } = theForm(jiraCloud, ANOTHER);

		expect(judgeConnectionForm(beingCreated)).toEqual({ canSave: false });
	});

	it("a tracker without an address never asks for its secret again", () => {
		const linear = aMethod("linear.apikey", null, "Api Key", "API Key");

		expect(
			judgeConnectionForm({
				...theForm(linear, ""),
				loaded: { methodKey: "linear.apikey", address: undefined },
			}),
		).toEqual({ canSave: true });
	});
});

describe("the fields of a connection form", () => {
	const anOption = (
		key: string,
		value: string,
		traits: Partial<IWorkTrackingSystemOption> = {},
	): IWorkTrackingSystemOption => ({
		key,
		value,
		isSecret: false,
		isOptional: false,
		...traits,
	});

	const storedOptions = [
		anOption("Jira Url", LOADED),
		anOption("Api Token", "a value from the server", {
			isSecret: true,
			secretState: "Unreadable",
		}),
		anOption("oauth.clientSecret", "left over", { isSecret: true }),
		anOption("Request Timeout In Seconds", "100", { isOptional: true }),
	];

	it("a new connection starts on the tracker's first way to sign in, empty, with the other settings as the tracker suggests them", () => {
		expect(
			fieldsOfNewConnection({
				options: storedOptions,
				availableAuthenticationMethods: [jiraCloud, jiraOAuth],
			}),
		).toEqual({
			method: jiraCloud,
			authOptions: [
				anOption("Jira Url", ""),
				anOption("Api Token", "", { isSecret: true }),
			],
			otherOptions: [
				anOption("Request Timeout In Seconds", "100", { isOptional: true }),
			],
		});
	});

	it("a tracker without a way to sign in shows only its settings", () => {
		expect(
			fieldsOfNewConnection({ options: [anOption("Delimiter", ",")] }),
		).toEqual({
			method: null,
			authOptions: [],
			otherOptions: [anOption("Delimiter", ",")],
		});
	});

	it("a stored connection shows no secret and leaves out what belongs to another way to sign in", () => {
		expect(
			fieldsOfStoredConnection({
				options: storedOptions,
				authenticationMethodKey: "jira.cloud",
				availableAuthenticationMethods: [jiraOAuth, jiraCloud],
			}),
		).toEqual({
			method: jiraCloud,
			authOptions: [
				anOption("Jira Url", LOADED),
				anOption("Api Token", "", {
					isSecret: true,
					secretState: "Unreadable",
				}),
			],
			otherOptions: [
				anOption("Request Timeout In Seconds", "100", { isOptional: true }),
			],
		});
	});

	it("a stored connection whose way to sign in no longer exists shows the first one", () => {
		expect(
			fieldsOfStoredConnection({
				options: storedOptions,
				authenticationMethodKey: "jira.retired",
				availableAuthenticationMethods: [jiraOAuth, jiraCloud],
			}).method,
		).toBe(jiraOAuth);
	});

	it("typing changes only the field it is typed in", () => {
		expect(
			withValue([anOption("a", "1"), anOption("b", "2")], "b", "typed"),
		).toEqual([anOption("a", "1"), anOption("b", "typed")]);
	});

	it("is filled in once only optional fields are empty", () => {
		const optional = anOption("timeout", "", { isOptional: true });

		expect(isFilledIn([anOption("a", "1"), optional])).toBe(true);
		expect(isFilledIn([anOption("a", ""), optional])).toBe(false);
	});
});

describe("the fields a tracker can have on top of its own", () => {
	it.each(["AzureDevOps", "Jira"] as const)("%s has them", (tracker) => {
		expect(hasAdditionalFields(tracker)).toBe(true);
	});

	it.each(["Linear", "Csv", "ServiceNow", "KanbanAsCode", null] as const)(
		"%s has none",
		(tracker) => {
			expect(hasAdditionalFields(tracker)).toBe(false);
		},
	);
});

describe("the words of a connection form", () => {
	it.each([
		["Jira", "Authentication Method", "Authentication"],
		[undefined, "Authentication Method", "Authentication"],
		["KanbanAsCode", "Access", "Access"],
	] as const)(
		"for %s the way to sign in is called %s and its fields %s",
		(tracker, choice, fields) => {
			expect(signInWordsOf(tracker)).toEqual({ choice, fields });
		},
	);

	it("an empty branch says which one is read, and other fields say nothing", () => {
		expect(placeholderOf("Branch")).toBe("default branch");
		expect(placeholderOf("Repository Url")).toBe("");
	});
});

describe("the steps of creating a connection", () => {
	it.each([
		[undefined, ["choose", "configuration", "name"]],
		["Jira", ["choose", "configuration", "itemTypes", "name"]],
		["Linear", ["choose", "configuration", "name"]],
		["Csv", ["choose", "configuration", "name"]],
		["KanbanAsCode", ["choose", "configuration", "name"]],
	])("for %s are %j", (tracker, stages) => {
		expect(stagesFor(tracker)).toEqual(stages);
	});

	it.each([
		["https://lighthouse.example", "https://lighthouse.example"],
		["", "https://page.example"],
		[null, "https://page.example"],
	])(
		"with the server's address %j the OAuth callback is under %s",
		(baseUrl, root) => {
			expect(oauthCallbackUrl(baseUrl, "https://page.example")).toBe(
				`${root}/api/oauth/callback`,
			);
		},
	);
});
