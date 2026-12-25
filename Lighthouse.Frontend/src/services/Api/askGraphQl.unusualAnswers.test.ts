import type { InternalAxiosRequestConfig } from "axios";
import { describe, expect, it, vi } from "vitest";
import { ReportsApi } from "../../modules/reports/ReportsApi";
import { askGraphQl } from "./askGraphQl";

const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const theServerAnswers = (data: unknown) =>
	server.mockImplementation((config: InternalAxiosRequestConfig) =>
		Promise.resolve({ data, status: 200, statusText: "", headers: {}, config }),
	);

describe("An unusual question or answer over GraphQL", () => {
	it("sends a question without a name as one without a name", async () => {
		theServerAnswers({ data: { query: "text" } });

		await askGraphQl("{query text}", {});

		const sent = JSON.parse(server.mock.lastCall?.[0].data);
		expect(sent).toEqual({ query: "{query text}", variables: {} });
	});

	it("fails with the server's message when an error gives no reason at all", async () => {
		theServerAnswers({ errors: [{ message: "Too deep" }] });

		await expect(askGraphQl("{ unit }", {})).rejects.toMatchObject({
			code: "GRAPHQL_ERROR",
			message: "Too deep",
		});
	});

	it("fails when the answer holds neither data nor an error", async () => {
		theServerAnswers({ data: null });

		await expect(askGraphQl("{ unit }", {})).rejects.toMatchObject({
			code: "INVALID_RESPONSE",
			message: "Received an unexpected response from the server.",
		});
	});

	it("reads a unit the server answers with nothing as one that does not exist", async () => {
		theServerAnswers({ data: { unit: null } });

		await expect(
			new ReportsApi().getReports({ level: 3, id: 12 }),
		).rejects.toMatchObject({ code: 404, message: "No such unit." });
	});

	it.each([
		[
			"no unit as a report that is gone",
			null,
			{ code: 404, problemCode: "not-found" },
		],
		[
			"neither a report nor a reason as a failure",
			{ report: { report: null, refusal: null } },
			{ code: "INVALID_RESPONSE" },
		],
		[
			"a report without its content as a failure",
			{
				report: {
					report: { id: 5, shownMetricKeys: [], thenAndNow: null },
					refusal: null,
				},
			},
			{ code: "INVALID_RESPONSE" },
		],
	])("reads %s", async (_what, unit, failure) => {
		theServerAnswers({ data: { unit } });

		await expect(
			new ReportsApi().getReport({ level: 3, id: 12 }, 5),
		).rejects.toMatchObject(failure);
	});
});
