import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { createElement, type ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import type { IWorkTrackingSystemConnection } from "../../models/WorkTracking/WorkTrackingSystemConnection";

// Stands in for the server at the last step before the network, so the question and the handling of refusals are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

type ConnectionsState = {
	status: string;
	connections?: IWorkTrackingSystemConnection[];
};

// Looked up rather than imported, so that a list that is not there yet fails a check instead of the whole file.
const entries = import.meta.glob<{ useConnections?: () => ConnectionsState }>(
	"./index.ts",
	{ eager: true },
);

const theServerAnswers = (body: unknown) =>
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => ({
		data: JSON.stringify(body),
		status: 200,
		statusText: "",
		headers: { "content-type": "application/json" },
		config,
	}));

const readTheConnections = () => {
	const useConnections = entries["./index.ts"]?.useConnections;
	expect(
		useConnections,
		"WHAT: the connections module offers no useConnections. WHY: Settings reads the list through the module. HOW: export useConnections from its index.",
	).toBeTypeOf("function");
	const client = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	return renderHook(() => (useConnections as () => ConnectionsState)(), {
		wrapper: ({ children }: { children: ReactNode }) =>
			createElement(QueryClientProvider, { client }, children),
	}).result;
};

const aConnection = (
	id: number,
	tracker: string,
	method: string,
	signIn: { needsReconnect?: boolean; needsConsent?: boolean } = {},
) => ({
	id,
	name: `Connection ${id}`,
	tracker,
	version: "5f0c1e52-6b0e-4d7e-9a53-0a4c7d1f2b11",
	highestPlace: null,
	signIn: {
		method,
		needsReconnect: false,
		grantedRights: null,
		needsConsent: false,
		...signIn,
	},
	options: [],
	additionalFields: [],
	writeBackMappings: [],
	defaults: {
		parentSourcesForLeafUnits: null,
		parentSourcesForUpperUnits: null,
		dependencyFieldForUpperUnits: null,
		sizeEstimateFieldForUpperUnits: null,
		featureOwnerFieldForUpperUnits: null,
		estimationForLeafUnits: null,
		estimationForUpperUnits: null,
	},
	supportedDefaults: [],
	usedBy: { leafUnits: 0, upperUnits: 0 },
});

describe("The list of connections", () => {
	it("names each tracker as the pages know it and says which sign-in needs attention, in the server's order", async () => {
		theServerAnswers({
			data: {
				connections: [
					aConnection(5, "JIRA", "jira.oauth", { needsReconnect: true }),
					aConnection(4, "AZURE_DEV_OPS", "ado.oauth", { needsConsent: true }),
					aConnection(3, "LINEAR", "linear.apikey"),
					aConnection(2, "CSV", "none"),
					aConnection(1, "SERVICE_NOW", "servicenow.basic"),
				],
			},
		});

		const list = readTheConnections();

		await waitFor(() => expect(list.current.status).toBe("ready"));
		expect(
			list.current.connections?.map((connection) => [
				connection.id,
				connection.name,
				connection.workTrackingSystem,
				connection.authenticationMethodKey,
				connection.requiresReconnect,
				connection.needsWriteConsent,
			]),
		).toEqual([
			[5, "Connection 5", "Jira", "jira.oauth", true, false],
			[4, "Connection 4", "AzureDevOps", "ado.oauth", false, true],
			[3, "Connection 3", "Linear", "linear.apikey", false, false],
			[2, "Connection 2", "Csv", "none", false, false],
			[1, "Connection 1", "ServiceNow", "servicenow.basic", false, false],
		]);
	});

	it("tells a refusal from a failure, because only a failure is worth a Retry", async () => {
		theServerAnswers({
			data: null,
			errors: [
				{
					message: "You are not allowed to do this.",
					extensions: { code: "not-allowed" },
				},
			],
		});

		const list = readTheConnections();

		await waitFor(() => expect(list.current.status).toBe("refused"));
	});
});
