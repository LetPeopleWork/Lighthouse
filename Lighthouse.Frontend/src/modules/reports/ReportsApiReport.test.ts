import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen } from "@testing-library/react";
import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { createElement } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "../../services/Api/ApiError";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import type { IReportService } from "../../services/Api/ReportService";
import { createMockApiServiceContext } from "../../tests/MockApiServiceProvider";
import type { IReportOwner } from "./models/Report";
import { ReportsApi } from "./ReportsApi";
import notAllowed from "./samples/not-allowed-answer.json";
import reportAnswer from "./samples/report-answer.json";
import { retriesUnlessFinal } from "./unit/reportReadFailures";
import { useReportEditing } from "./unit/useReportEditing";
import { finalFailureOf } from "./unit/wizard/reportRefusalCopy";

// Both samples are the server's own answers: a backend test fails when it stops giving them.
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
const NO_ACCESS = "You don't have access to this report.";

/** The report, or what reading it failed with, so a failure shows as a different answer. */
const reading = (): Promise<unknown> => {
	const api = new ReportsApi() as {
		getReport?: (owner: IReportOwner, id: number) => Promise<unknown>;
	};
	return Promise.resolve()
		.then(() => api.getReport?.(CHECKOUT, 4))
		.catch((error: unknown) => error);
};

const shown = (value: number, sampleSize: number) => ({
	value,
	sampleSize,
	absentReason: null,
});

const aDash = (absentReason: string) => ({
	value: null,
	sampleSize: null,
	absentReason,
});

const noFinishedItems = aDash("no-finished-items");

const theReport = {
	id: 4,
	name: "Engagement start",
	templateKey: "then-and-now",
	ownerLevel: 3,
	ownerId: 12,
	createdOn: "2026-09-01",
	concurrencyToken: "11111111-1111-1111-1111-111111111111",
	shownMetricKeys: ["cycle-time", "throughput"],
	thenAndNow: {
		thenWindow: { start: "2026-06-01", end: "2026-06-30", lengthDays: 30 },
		nowWindow: { start: "2026-09-03", end: "2026-10-02", lengthDays: 30 },
		thenRebuildable: true,
		metrics: {
			"cycle-time": {
				atThen: { p85: shown(21, 38), p50: noFinishedItems },
				atNow: {
					p95: noFinishedItems,
					p85: noFinishedItems,
					p70: noFinishedItems,
					p50: noFinishedItems,
				},
			},
			throughput: {
				atThen: { total: shown(45, 30), perDay: shown(1.5, 30) },
				atNow: { total: shown(0, 30), perDay: shown(0, 30) },
			},
		},
	},
};

/** The server's answer with what a later version may have stored in it. */
const anAnswerFromALaterVersion = () => {
	const answer = structuredClone(reportAnswer);
	const report = answer.data.unit.report.report;
	report.shownMetricKeys = ["signals-per-week", "throughput"];
	report.thenAndNow.metrics = [
		{
			key: "signals-per-week",
			atThen: [
				{
					number: "weekly",
					value: null,
					sampleSize: null,
					absentReason: "paused",
				},
			],
			atNow: [],
		},
	] as unknown as typeof report.thenAndNow.metrics;
	return answer;
};

const refusedWith = (reason: string) => ({
	data: {
		unit: {
			report: { report: null, refusal: { reason, earliestStart: null } },
		},
	},
});

const noSuchUnit = {
	errors: [
		{
			message: "No such unit.",
			path: ["unit"],
			extensions: { code: "not-found" },
		},
	],
	data: { unit: null },
};

/** Edit, pressed on a list that knows only which report it is. */
const EditFromTheList = () => {
	const editing = useReportEditing(CHECKOUT);
	return createElement(
		"div",
		null,
		createElement(
			"button",
			{ type: "button", onClick: () => editing.ask({ id: 4 }) },
			"Edit",
		),
		editing.element,
	);
};

describe("Reading one report", () => {
	beforeEach(() => {
		server.mockReset();
	});

	it("reads the server's report as the screens know it, with the unit it was asked for", async () => {
		theServerAnswers(reportAnswer);

		const report = await reading();

		expect(report).toStrictEqual(theReport);
		expect(server).toHaveBeenCalledTimes(1);
		expect(JSON.parse(server.mock.calls[0][0].data).variables).toEqual({
			level: 3,
			number: 12,
			id: 4,
		});
	});

	it("keeps a metric of a later version and reads a reason it has no words for as unknown", async () => {
		theServerAnswers(anAnswerFromALaterVersion());

		const report = await reading();

		expect(report).toMatchObject({
			shownMetricKeys: ["signals-per-week", "throughput"],
		});
		expect(
			(report as { thenAndNow?: { metrics: unknown } }).thenAndNow?.metrics,
		).toStrictEqual({
			"signals-per-week": { atThen: { weekly: aDash("unknown") }, atNow: {} },
		});
	});

	it.each([
		{
			when: "the report is gone",
			body: refusedWith("NOT_FOUND"),
			code: 404,
			problemCode: "not-found",
			words: "This report no longer exists.",
		},
		{
			when: "the unit is gone",
			body: noSuchUnit,
			code: 404,
			problemCode: "not-found",
			words: "This report no longer exists.",
		},
		{
			when: "a newer version made the report",
			body: refusedWith("TEMPLATE_NOT_SUPPORTED"),
			code: 422,
			problemCode: "template-not-supported",
			words:
				"This report was made by a newer version of Lighthouse and can't be shown here.",
		},
		{
			when: "the reader may not read the unit",
			body: notAllowed,
			code: 403,
			problemCode: "not-allowed",
			words: NO_ACCESS,
		},
	])(
		"says so for good when $when",
		async ({ body, code, problemCode, words }) => {
			theServerAnswers(body);

			const failure = await reading();

			expect(failure).toMatchObject({ name: "ApiError", code, problemCode });
			expect(finalFailureOf(failure)).toBe(words);
			expect(retriesUnlessFinal(3)(0, failure as Error)).toBe(false);
			// A server without a valid licence answers 403 too, and that is not a missing right on the unit.
			expect(
				finalFailureOf(new ApiError(403, "No valid licence.")),
			).toBeUndefined();
		},
	);

	it.each([
		{
			when: "the server fails unexpectedly",
			theRequestFails: () =>
				theServerAnswers({
					errors: [{ message: "Unexpected Execution Error", path: ["unit"] }],
					data: { unit: null },
				}),
		},
		{
			when: "the connection is lost",
			theRequestFails: () =>
				server.mockRejectedValue(new AxiosError("Network Error")),
		},
	])("keeps Retry and asks again when $when", async ({ theRequestFails }) => {
		theRequestFails();

		const failure = await reading();

		expect(failure).toMatchObject({ name: "ApiError" });
		expect(finalFailureOf(failure)).toBeUndefined();
		expect(retriesUnlessFinal(1)(0, failure as Error)).toBe(true);
	});

	it("says that access is missing when Edit is asked for on a report of a unit the reader may not read", async () => {
		const refused = vi
			.fn()
			.mockRejectedValue(
				new ApiError(403, "Refused.", undefined, undefined, "not-allowed"),
			);
		const context = createMockApiServiceContext({
			reportService: { getReport: refused } as unknown as IReportService,
			reportsApi: { getReport: refused } as unknown as ReportsApi,
		});

		render(
			createElement(
				QueryClientProvider,
				{ client: new QueryClient() },
				createElement(
					ApiServiceContext.Provider,
					{ value: context },
					createElement(EditFromTheList),
				),
			),
		);
		fireEvent.click(screen.getByRole("button", { name: "Edit" }));

		expect(await screen.findByRole("alert")).toHaveTextContent(NO_ACCESS);
	});
});
