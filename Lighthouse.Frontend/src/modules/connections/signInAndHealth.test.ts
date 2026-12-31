import type { InternalAxiosRequestConfig } from "axios";
import { beforeEach, expect, it, vi } from "vitest";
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

const theServerSends = (body: unknown) =>
	server.mockImplementation((config: InternalAxiosRequestConfig) =>
		Promise.resolve({
			data: JSON.stringify(body),
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		}),
	);

const theServerAnswers = (data: unknown) => theServerSends({ data });

const whatWasSent = (): {
	query: string;
	variables: Record<string, unknown>;
} => JSON.parse(server.mock.lastCall?.[0].data);

interface Health {
	connectionId: number;
	connectionName: string;
	workTrackingSystem: string;
	state: string;
	message?: string | null;
	observedAt?: string | null;
}

interface SignInAndHealthPort {
	getConnectionHealth(): Promise<Health[]>;
	testConnection(connectionId: number): Promise<Health>;
	startSignIn(connectionId: number): Promise<string>;
	endSignIn(connectionId: number): Promise<void>;
}

const theModule = () => new ConnectionsApi() as unknown as SignInAndHealthPort;

const observedAt = "2026-07-30T08:15:00.000Z";

const asAnswered = (
	connectionId: number,
	tracker: string,
	state: string,
	message: string | null,
) => ({
	connectionId,
	connectionName: `Connection ${connectionId}`,
	tracker,
	state,
	message,
	observedAt: message === null ? null : observedAt,
});

const asShown = (
	connectionId: number,
	workTrackingSystem: string,
	state: string,
	message: string | null,
) => ({
	connectionId,
	connectionName: `Connection ${connectionId}`,
	workTrackingSystem,
	state,
	message,
	observedAt: message === null ? null : observedAt,
});

it("hands the popover each connection's health in the words it already shows", async () => {
	theServerAnswers({
		connectionHealth: [
			asAnswered(1, "JIRA", "UNKNOWN", null),
			asAnswered(2, "AZURE_DEV_OPS", "HEALTHY", "Connected."),
			asAnswered(3, "LINEAR", "UNREACHABLE", "No answer."),
			asAnswered(4, "SERVICE_NOW", "AUTHENTICATION_FAILED", "Refused."),
		],
	});

	await expect(theModule().getConnectionHealth()).resolves.toEqual([
		asShown(1, "Jira", "Unknown", null),
		asShown(2, "AzureDevOps", "Healthy", "Connected."),
		asShown(3, "Linear", "Unreachable", "No answer."),
		asShown(4, "ServiceNow", "AuthenticationFailed", "Refused."),
	]);

	expect(server).toHaveBeenCalledTimes(1);
});

it("tests one connection and hands on the verdict", async () => {
	theServerAnswers({
		testConnection: asAnswered(7, "CSV", "UNREACHABLE", "No answer."),
	});

	await expect(theModule().testConnection(7)).resolves.toEqual(
		asShown(7, "Csv", "Unreachable", "No answer."),
	);

	expect(whatWasSent().query).toMatch(/^\s*mutation[\s\S]*testConnection/);
	expect(Object.values(whatWasSent().variables)).toEqual([7]);
});

// A popover that keeps what it showed depends on the read failing rather than answering an empty list.
it("fails the read of the health when the server cannot answer it", async () => {
	theServerSends({ errors: [{ message: "Unexpected Execution Error" }] });

	await expect(theModule().getConnectionHealth()).rejects.toThrow(
		"Unexpected Execution Error",
	);
});

it("starts the sign-in of one connection and hands on the address to open", async () => {
	theServerAnswers({
		startTrackerSignIn: {
			authorizationUrl: "https://provider.example/authorize?state=abc",
			refusal: null,
		},
	});

	await expect(theModule().startSignIn(7)).resolves.toBe(
		"https://provider.example/authorize?state=abc",
	);

	expect(whatWasSent().query).toMatch(/^\s*mutation[\s\S]*startTrackerSignIn/);
	expect(Object.values(whatWasSent().variables)).toEqual([7]);
});

it("ends the sign-in of one connection", async () => {
	theServerAnswers({ endTrackerSignIn: { refusal: null } });

	await expect(theModule().endSignIn(7)).resolves.toBeUndefined();

	expect(whatWasSent().query).toMatch(/^\s*mutation[\s\S]*endTrackerSignIn/);
	expect(Object.values(whatWasSent().variables)).toEqual([7]);
});

const refusedWithoutPremium = [
	[
		"start",
		{
			startTrackerSignIn: {
				authorizationUrl: null,
				refusal: { reason: "NOT_PREMIUM" },
			},
		},
		() => theModule().startSignIn(7),
	],
	[
		"end",
		{ endTrackerSignIn: { refusal: { reason: "NOT_PREMIUM" } } },
		() => theModule().endSignIn(7),
	],
] as const;

it.each(refusedWithoutPremium)(
	"fails to %s a sign-in that needs Premium",
	async (_, answer, ask) => {
		theServerAnswers(answer);

		const failure = await ask().catch((error: unknown) => error);

		expect(failure).toBeInstanceOf(ApiError);
		expect(failure).toMatchObject({ code: 403 });
	},
);
