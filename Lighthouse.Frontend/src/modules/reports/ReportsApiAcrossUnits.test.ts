import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type {
	INewReportsForOwners,
	IReportCreationOutcome,
} from "./models/ReportsAcrossOwners";
import { ReportsApi } from "./ReportsApi";
import notAllowed from "./samples/not-allowed-answer.json";
import answers from "./samples/reports-across-units-answers.json";

// The samples are the server's own answers: a backend test fails when it stops giving them.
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

type AcrossUnits = {
	getAllReports: () => Promise<unknown>;
	getCreationOptions: () => Promise<unknown>;
	createReportsInBulk: (request: INewReportsForOwners) => Promise<unknown>;
	removeReportsInBulk: (reportIds: number[]) => Promise<unknown>;
};

/** What the call answered, or what it failed with, so a failure shows as a different answer. */
const asking = (
	call: (api: AcrossUnits) => Promise<unknown>,
): Promise<unknown> =>
	Promise.resolve()
		.then(() => call(new ReportsApi() as unknown as AcrossUnits))
		.catch((error: unknown) => error);

const sentVariables = () =>
	server.mock.calls.map(([config]) => JSON.parse(config.data).variables);

const REPORT = {
	templateKey: "then-and-now" as const,
	name: "Engagement start",
	shownMetricKeys: ["wip" as const],
	thenAndNow: { thenEndDate: "2026-07-31", thenLengthDays: 30 },
};

/** The wizard hands over the units as it listed them, so they carry more than the server takes. */
const LISTED_UNITS = [
	{ ownerLevel: 3, ownerId: 12, ownerName: "Checkout 3-12" },
	{ ownerLevel: 1, ownerId: 7, ownerName: "Checkout 1-7" },
];
const REQUEST: INewReportsForOwners = { ...REPORT, owners: LISTED_UNITS };

const list = (api: AcrossUnits) => api.getAllReports();
const options = (api: AcrossUnits) => api.getCreationOptions();
const create = (api: AcrossUnits) => api.createReportsInBulk(REQUEST);
const remove = (api: AcrossUnits) => api.removeReportsInBulk([5, 4, 999]);

/** A unit without a first day is read the same whether that is said as null or not said. */
const outcomesOf = (answer: unknown) =>
	Array.isArray(answer)
		? (answer as IReportCreationOutcome[]).map((outcome) => ({
				...outcome,
				earliestStart: outcome.earliestStart ?? undefined,
			}))
		: answer;

const ALL_METRICS = [
	"cycle-time",
	"throughput",
	"wip",
	"work-item-age",
	"arrivals",
];

describe("The reports of every unit", () => {
	beforeEach(() => {
		server.mockReset();
	});

	it("lists them as the page knows them, each with the name of its unit", async () => {
		theServerAnswers(answers.list);

		const listed = await asking(list);

		expect(listed).toEqual({
			reports: [
				{
					id: 4,
					name: "Engagement start",
					templateKey: "then-and-now",
					createdOn: "2026-09-01",
					ownerLevel: 1,
					ownerId: 7,
					ownerName: "Checkout 1-7",
					thenAndNow: { thenRebuildable: true },
				},
				{
					id: 5,
					name: "Made by a later version",
					templateKey: "signal",
					createdOn: "2026-09-01",
					ownerLevel: 3,
					ownerId: 12,
					ownerName: "Checkout 3-12",
				},
			],
		});
	});

	it("reads what creating needs, with the values of a leaf and of an upper unit", async () => {
		theServerAnswers(answers.options);

		const read = await asking(options);

		expect(read).toEqual({
			today: "2026-10-02",
			minimumLengthDays: 14,
			templates: [
				{
					templateKey: "then-and-now",
					metricKeysByRole: { leaf: ALL_METRICS, upper: ALL_METRICS },
					chartsByRole:
						answers.options.data.reportCreationOptions.templates[0].charts,
				},
				{
					templateKey: "metrics",
					metricKeysByRole: { leaf: [], upper: [] },
					chartsByRole:
						answers.options.data.reportCreationOptions.templates[1].charts,
				},
			],
			owners: [
				{
					ownerLevel: 1,
					ownerId: 7,
					ownerName: "Checkout 1-7",
					earliestStart: "2025-10-02",
				},
				{
					ownerLevel: 3,
					ownerId: 12,
					ownerName: "Checkout 3-12",
					earliestStart: "2025-10-02",
				},
			],
		});
	});

	it("creates for several units, naming each by level and number, and answers each one", async () => {
		theServerAnswers(answers.created);

		const outcomes = await asking(create);

		expect(outcomesOf(outcomes)).toEqual([
			{ ownerLevel: 3, ownerId: 12, status: "notCreated", code: "not-admin" },
			{
				ownerLevel: 1,
				ownerId: 7,
				ownerName: "Checkout 1-7",
				status: "created",
				reportId: 6,
			},
		]);
		expect(sentVariables()).toStrictEqual([
			{
				units: [
					{ level: 3, number: 12 },
					{ level: 1, number: 7 },
				],
				report: REPORT,
			},
		]);
	});

	it("keeps the first day a unit still holds when its window reaches further back", async () => {
		theServerAnswers(answers.outsideHistory);

		const outcomes = await asking(create);

		expect(outcomes).toEqual([
			{
				ownerLevel: 1,
				ownerId: 7,
				ownerName: "Checkout 1-7",
				status: "notCreated",
				code: "then-before-cutoff",
				earliestStart: "2025-10-02",
			},
		]);
	});

	it("removes several reports and answers each one", async () => {
		theServerAnswers(answers.removed);

		const outcomes = await asking(remove);

		expect(outcomes).toEqual([
			{ reportId: 5, status: "notRemoved", code: "not-admin" },
			{ reportId: 4, status: "removed" },
			{ reportId: 999, status: "removed", code: "already-gone" },
		]);
		expect(sentVariables()).toStrictEqual([{ ids: [5, 4, 999] }]);
	});

	it.each([
		["a creation refused as a whole", create, answers.tooManyUnits, 400],
		["a removal refused as a whole", remove, answers.tooManyReports, 400],
		["a list that may not be read", list, notAllowed, 403],
	])("fails on %s", async (_, call, answer, code) => {
		theServerAnswers(answer);

		const failure = await asking(call);

		expect(failure).toMatchObject({ name: "ApiError", code });
		expect(server).toHaveBeenCalledTimes(1);
	});

	it.each([
		["the list", list],
		["the choices", options],
		["a creation", create],
		["a removal", remove],
	])("fails on %s when the connection is lost", async (_, call) => {
		server.mockRejectedValue(new AxiosError("Network Error", "ERR_NETWORK"));

		const failure = await asking(call);

		expect(failure).toMatchObject({ name: "ApiError", code: "UNKNOWN" });
		expect(server).toHaveBeenCalledTimes(1);
	});
});
