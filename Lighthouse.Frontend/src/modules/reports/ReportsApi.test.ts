import type { InternalAxiosRequestConfig } from "axios";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IReportOwner } from "./models/Report";
import { ReportsApi } from "./ReportsApi";
import notAllowed from "./samples/not-allowed-answer.json";
import unitReports from "./samples/unit-reports-answer.json";

// Both samples are the server's own answers: a backend test fails when it stops giving them byte for byte.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const theServerAnswers = (body: unknown) =>
	server.mockImplementation((config: InternalAxiosRequestConfig) =>
		Promise.resolve({
			data: JSON.stringify(body),
			status: 200,
			statusText: "OK",
			headers: { "content-type": "application/json" },
			config,
		}),
	);

const CHECKOUT: IReportOwner = { level: 3, id: 12 };

describe("Reading the reports of a unit", () => {
	beforeEach(() => {
		server.mockReset();
	});

	it("reads the server's list as the screens know it, with the unit each report is on", async () => {
		const { unit } = unitReports.data;
		theServerAnswers({
			data: {
				unit: {
					...unit,
					reportCreation: {
						...unit.reportCreation,
						blockedTemplateKeys: ["metrics"],
					},
				},
			},
		});

		const list = await new ReportsApi()
			.getReports(CHECKOUT)
			.catch((error: unknown) => error);

		expect(server).toHaveBeenCalledTimes(1);
		expect(list).toStrictEqual({
			creationBlockedByCap: false,
			communityCap: 1,
			fullTypes: ["metrics"],
			reports: [
				{
					id: 4,
					name: "Engagement start",
					templateKey: "then-and-now",
					ownerLevel: 3,
					ownerId: 12,
					createdOn: "2026-09-01",
					thenAndNow: { thenRebuildable: true },
				},
				{
					id: 5,
					name: "Before the reorganisation",
					templateKey: "then-and-now",
					ownerLevel: 3,
					ownerId: 12,
					createdOn: "2026-09-15",
					thenAndNow: { thenRebuildable: false },
				},
				{
					id: 9,
					name: "Made by a later version",
					templateKey: "signal",
					ownerLevel: 3,
					ownerId: 12,
					createdOn: "2026-09-30",
				},
			],
		});
		expect(JSON.parse(server.mock.calls[0][0].data).variables).toEqual({
			level: 3,
			number: 12,
		});
	});

	it("fails with the reason not-allowed on the server's refusal", async () => {
		theServerAnswers(notAllowed);

		await expect(new ReportsApi().getReports(CHECKOUT)).rejects.toMatchObject({
			name: "ApiError",
			code: 403,
			problemCode: "not-allowed",
		});
	});
});
