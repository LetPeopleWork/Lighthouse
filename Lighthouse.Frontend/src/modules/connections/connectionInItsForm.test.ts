import type { InternalAxiosRequestConfig } from "axios";
import { expect, it, vi } from "vitest";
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
