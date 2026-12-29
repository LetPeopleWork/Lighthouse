import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { INewReport, IReportEdit, IReportOwner } from "./models/Report";
import { ReportsApi } from "./ReportsApi";
import notAllowed from "./samples/not-allowed-answer.json";
import answers from "./samples/report-changes-answers.json";
import type { RefusalWords } from "./unit/wizard/refusalWords";
import {
	COULD_NOT_SAVE,
	refusalCopyFor,
} from "./unit/wizard/reportRefusalCopy";
import {
	isGone,
	isStaleSave,
	STALE_SAVE,
	saveFailureCopyFor,
} from "./unit/wizard/reportWizardRules";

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

const CHECKOUT: IReportOwner = { level: 3, id: 12 };
const UNIT = { level: 3, number: 12 };

const NEW_REPORT: INewReport = {
	templateKey: "then-and-now",
	name: "A second look",
	shownMetricKeys: ["wip"],
	thenAndNow: { thenEndDate: "2026-07-31", thenLengthDays: 30 },
};

const EDIT: IReportEdit = {
	name: "Engagement start, revised",
	shownMetricKeys: ["throughput"],
	concurrencyToken: "11111111-1111-1111-1111-111111111111",
};

type Changes = {
	getTemplates: (owner: IReportOwner) => Promise<unknown>;
	createReport: (owner: IReportOwner, report: INewReport) => Promise<unknown>;
	editReport: (
		owner: IReportOwner,
		id: number,
		edit: IReportEdit,
	) => Promise<unknown>;
	deleteReport: (owner: IReportOwner, id: number) => Promise<unknown>;
};

/** What the call answered, or what it failed with, so a failure shows as a different answer. */
const asking = (call: (api: Changes) => Promise<unknown>): Promise<unknown> =>
	Promise.resolve()
		.then(() => call(new ReportsApi() as unknown as Changes))
		.catch((error: unknown) => error);

const sentVariables = () =>
	server.mock.calls.map(([config]) => JSON.parse(config.data).variables);

const create = (api: Changes) => api.createReport(CHECKOUT, NEW_REPORT);
const edit = (api: Changes) => api.editReport(CHECKOUT, 4, EDIT);
const remove = (api: Changes) => api.deleteReport(CHECKOUT, 4);

const WORDS: RefusalWords = {
	minimumLengthDays: 14,
	earliestStart: null,
	ownerTerm: "Portfolio",
	workItemsTerm: "Work Items",
	thenLengthDays: 30,
};

const refused = (mutation: string, reason: string) => ({
	data: {
		[mutation]: { report: null, refusal: { reason, earliestStart: null } },
	},
});

describe("Changing a report", () => {
	beforeEach(() => {
		server.mockReset();
	});

	it("reads the choices a new report starts from", async () => {
		theServerAnswers(answers.templates);

		const choices = await asking((api) => api.getTemplates(CHECKOUT));

		expect(choices).toStrictEqual(answers.templates.data.unit.reportTemplates);
		expect(sentVariables()).toStrictEqual([UNIT]);
	});

	it("creates a report and answers its id", async () => {
		theServerAnswers(answers.created);

		const id = await asking(create);

		expect(id).toBe(5);
		expect(sentVariables()).toStrictEqual([{ unit: UNIT, report: NEW_REPORT }]);
	});

	it("saves an edit and answers the whole report as the screens know it", async () => {
		theServerAnswers(answers.edited);

		const report = await asking(edit);

		expect(report).toMatchObject({
			id: 4,
			name: "Engagement start, revised",
			ownerLevel: 3,
			ownerId: 12,
			concurrencyToken: "22222222-2222-2222-2222-222222222222",
			shownMetricKeys: ["throughput"],
			thenAndNow: {
				metrics: { throughput: { atThen: { total: { value: 45 } } } },
			},
		});
		expect(sentVariables()).toStrictEqual([{ unit: UNIT, id: 4, edit: EDIT }]);
	});

	it("deletes a report", async () => {
		theServerAnswers(answers.deleted);

		const answer = await asking(remove);

		expect(answer).toBeUndefined();
		expect(sentVariables()).toStrictEqual([{ unit: UNIT, id: 4 }]);
	});

	it("words a refused creation with the earliest day the server names", async () => {
		theServerAnswers(answers.refused);

		const failure = await asking(create);

		expect(failure).toMatchObject({
			name: "ApiError",
			code: 400,
			problemCode: "then-before-cutoff",
			earliestStart: "2025-10-02",
		});
		expect(refusalCopyFor(failure, WORDS)).toContain("2 Oct 2025");
	});

	it("says that someone else changed the report when an edit is outdated", async () => {
		theServerAnswers(refused("editReport", "CHANGED_MEANWHILE"));

		const failure = await asking(edit);

		expect(isStaleSave(failure)).toBe(true);
		expect(saveFailureCopyFor(failure, WORDS)).toBe(STALE_SAVE);
	});

	it("counts a report somebody else deleted first as gone", async () => {
		theServerAnswers({
			data: {
				deleteReport: {
					refusal: { reason: "NOT_FOUND", earliestStart: null },
				},
			},
		});

		const failure = await asking(remove);

		expect(isGone(failure)).toBe(true);
	});

	it.each([
		{ change: "a creation", call: create },
		{ change: "an edit", call: edit },
		{ change: "a delete", call: remove },
	])(
		"keeps the general words when $change is not allowed or the connection is lost",
		async ({ call }) => {
			theServerAnswers({ ...notAllowed, data: null });
			const notAllowedFailure = await asking(call);
			server.mockRejectedValue(new AxiosError("Network Error"));
			const lost = await asking(call);

			// A change that is sent again on its own could happen twice.
			expect(server).toHaveBeenCalledTimes(2);

			expect(notAllowedFailure).toMatchObject({
				name: "ApiError",
				code: 403,
				problemCode: "not-allowed",
			});
			expect(lost).toMatchObject({ name: "ApiError" });
			for (const failure of [notAllowedFailure, lost]) {
				expect(isGone(failure)).toBe(false);
				expect(saveFailureCopyFor(failure, WORDS)).toBe(COULD_NOT_SAVE);
			}
		},
	);
});
