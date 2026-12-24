import axios, { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import notAllowed from "../../modules/reports/samples/not-allowed-answer.json";
import unitReports from "../../modules/reports/samples/unit-reports-answer.json";
import { ApiError } from "./ApiError";
import { askGraphQl } from "./askGraphQl";

// Stands in for the server at the last step before the network, so the address, the body and the handling of failures are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const NAMES_QUERY = "query Names($level: Int!) { unit(level: $level) }";

const theServerAnswers = (
	body: unknown,
	status = 200,
	contentType = "application/json",
) =>
	server.mockImplementation((config: InternalAxiosRequestConfig) => {
		const response = {
			data: typeof body === "string" ? body : JSON.stringify(body),
			status,
			statusText: "",
			headers: { "content-type": contentType },
			config,
		};
		return status < 400
			? Promise.resolve(response)
			: Promise.reject(
					new AxiosError("refused", undefined, config, null, response),
				);
	});

const requestsSent = (): string[] =>
	server.mock.calls.map(
		([config]) => `${config.method} ${axios.getUri(config)}`,
	);

const theFailureOf = async (question: Promise<unknown>): Promise<ApiError> => {
	const failure = await question.then(
		() => "answered",
		(error: unknown) => error,
	);
	expect(failure).toBeInstanceOf(ApiError);
	return failure as ApiError;
};

const letEverythingWaitingRun = () =>
	new Promise((resolve) => setTimeout(resolve, 0));

describe("Asking the server over GraphQL", () => {
	beforeEach(() => {
		server.mockReset();
		theServerAnswers({ data: { unit: null } });
	});

	it("posts the query, its name for the server's log and its variables, and hands on the data", async () => {
		theServerAnswers(unitReports);

		const answer = await askGraphQl(NAMES_QUERY, { level: 3 }).catch(
			(error: unknown) => error,
		);

		expect(answer).toEqual(unitReports.data);
		expect(JSON.parse(server.mock.calls[0][0].data)).toMatchObject({
			query: NAMES_QUERY,
			operationName: "Names",
			variables: { level: 3 },
		});
	});

	it("reaches the one address of the server with every question, early or late", async () => {
		await askGraphQl(NAMES_QUERY, { level: 1 }).catch(() => {});
		await letEverythingWaitingRun();
		await askGraphQl(NAMES_QUERY, { level: 1 }).catch(() => {});

		expect(requestsSent()).toEqual(["post /api/graphql", "post /api/graphql"]);
	});

	it.each([
		["not-allowed", 403, notAllowed],
		[
			"not-found",
			404,
			{
				errors: [
					{ message: "No such unit.", extensions: { code: "not-found" } },
				],
				data: { unit: null },
			},
		],
	])(
		"fails with the reason %s when the answer names it",
		async (reason, status, answer) => {
			theServerAnswers(answer);

			const failure = await theFailureOf(askGraphQl(NAMES_QUERY, { level: 1 }));

			expect([failure.code, failure.problemCode, failure.message]).toEqual([
				status,
				reason,
				answer.errors[0].message,
			]);
		},
	);

	it("does not take blocked mode for a unit that may not be read", async () => {
		const blocked =
			"Access denied: Premium license required for authentication feature.";
		theServerAnswers(blocked, 403, "text/plain");

		const failure = await theFailureOf(askGraphQl(NAMES_QUERY, { level: 1 }));

		expect([failure.code, failure.problemCode, failure.message]).toEqual([
			403,
			undefined,
			blocked,
		]);
	});

	it.each([
		["with no code", {}],
		["with a code of the server's own", { code: "HC0047" }],
	])(
		"fails for no named reason on an unexpected error %s, though the status is 200",
		async (_, extensions) => {
			theServerAnswers({
				errors: [{ message: "Unexpected Execution Error", extensions }],
				data: { unit: null },
			});

			const failure = await theFailureOf(askGraphQl(NAMES_QUERY, { level: 1 }));

			expect([403, 404]).not.toContain(failure.code);
			expect(["not-allowed", "not-found"]).not.toContain(failure.problemCode);
		},
	);

	it("says that the page is outdated when it is answered with a web page", async () => {
		theServerAnswers("<!doctype html><html></html>", 200, "text/html");

		const failure = await theFailureOf(askGraphQl(NAMES_QUERY, { level: 1 }));

		expect(failure.code).toBe("STALE_CLIENT");
	});
});

describe("Asking over GraphQL in the Standalone app", () => {
	beforeEach(() => {
		server.mockReset();
		theServerAnswers({ data: { unit: null } });
		vi.resetModules();
		vi.stubGlobal("__TAURI_INTERNALS__", {});
	});

	afterEach(() => {
		vi.unstubAllGlobals();
		sessionStorage.clear();
		vi.resetModules();
	});

	it("waits until the server has started, then reaches it where it listens, early or late", async () => {
		const { notifyBackendReady } = await import("../../utils/backendUrl");
		const { askGraphQl: ask } = await import("./askGraphQl");

		const early = ask(NAMES_QUERY, { level: 1 }).catch(() => {});
		await letEverythingWaitingRun();
		const sentBeforeTheStart = requestsSent();
		notifyBackendReady("http://localhost:5005");
		await early;
		await letEverythingWaitingRun();
		await ask(NAMES_QUERY, { level: 1 }).catch(() => {});

		expect(sentBeforeTheStart).toEqual([]);
		expect(requestsSent()).toEqual([
			"post http://localhost:5005/api/graphql",
			"post http://localhost:5005/api/graphql",
		]);
	});
});
