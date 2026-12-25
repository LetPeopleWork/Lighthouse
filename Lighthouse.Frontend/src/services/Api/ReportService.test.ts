import axios from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type {
	INewReport,
	IReportOwner,
} from "../../modules/reports/models/Report";
import { ownerOfReport } from "../../modules/reports/unit/reportOwner";
import { ApiError } from "./ApiError";
import { ReportService } from "./ReportService";

vi.mock("axios");
const mockedAxios = vi.mocked(axios, true);

const LIGHTSPEED: IReportOwner = { level: 1, id: 1 };
const APOLLO: IReportOwner = { level: 2, id: 3 };
const DIGITAL: IReportOwner = { level: 3, id: 8 };
const ENGAGEMENT_START_ID = 42;
const ENGAGEMENT_START = "Then & Now — engagement start";

const aListedReport = () => ({
	id: ENGAGEMENT_START_ID,
	name: ENGAGEMENT_START,
	templateKey: "then-and-now",
	ownerLevel: 1,
	ownerId: 1,
	createdOn: "2026-08-01",
	thenAndNow: { thenRebuildable: true },
});

/** A later version's report: listed with no Then & Now part at all. */
const aListedReportOfALaterType = () => ({
	id: 44,
	name: "Signals — flow alerts",
	templateKey: "signals",
	ownerLevel: 1,
	ownerId: 1,
	createdOn: "2026-09-20",
});

describe("ReportService", () => {
	let subject: ReportService;

	beforeEach(() => {
		mockedAxios.create.mockReturnThis();
		subject = new ReportService();
	});

	afterEach(() => {
		vi.resetAllMocks();
	});

	it("lists every report the caller can read from one call, each with its owner's name", async () => {
		const everyReport = {
			reports: [
				{ ...aListedReport(), ownerName: "Lightspeed" },
				{
					...aListedReportOfALaterType(),
					ownerLevel: 2,
					ownerId: 3,
					ownerName: "Apollo",
				},
			],
		};
		mockedAxios.get.mockResolvedValueOnce({ data: everyReport });

		const result = await subject.getAllReports();

		expect(mockedAxios.get).toHaveBeenCalledWith("/reports");
		expect(result.reports.map((r) => [ownerOfReport(r), r.ownerName])).toEqual([
			[LIGHTSPEED, "Lightspeed"],
			[APOLLO, "Apollo"],
		]);
	});

	it("refuses a cross-owner list in which a report has no owner name", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: { reports: [aListedReport()] },
		});

		await expect(subject.getAllReports()).rejects.toBeInstanceOf(ApiError);
	});

	it("reads what creating a report needs, each owner on its own level, a unit two levels above the Teams included", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: {
				today: "2026-10-27",
				minimumLengthDays: 14,
				templates: [
					{
						templateKey: "then-and-now",
						metricKeysByOwnerKind: {
							Team: ["cycle-time", "throughput"],
							Portfolio: ["wip"],
						},
					},
				],
				owners: [
					{
						ownerKind: "Team",
						ownerLevel: 1,
						ownerId: 21,
						ownerName: "Zenith",
						earliestStart: null,
					},
					{
						ownerKind: "Portfolio",
						ownerLevel: 3,
						ownerId: 31,
						ownerName: "Ocean Explorer",
						earliestStart: "2026-07-30",
					},
				],
			},
		});

		const options = await subject.getCreationOptions();

		expect(mockedAxios.get).toHaveBeenCalledWith("/reports/creation-options");
		expect(options).toEqual({
			today: "2026-10-27",
			minimumLengthDays: 14,
			templates: [
				{
					templateKey: "then-and-now",
					metricKeysByRole: {
						leaf: ["cycle-time", "throughput"],
						upper: ["wip"],
					},
				},
			],
			owners: [
				{
					ownerLevel: 1,
					ownerId: 21,
					ownerName: "Zenith",
					earliestStart: null,
				},
				{
					ownerLevel: 3,
					ownerId: 31,
					ownerName: "Ocean Explorer",
					earliestStart: "2026-07-30",
				},
			],
		});
	});

	const creationOptionsOffering = (metricKeysByOwnerKind: unknown) => ({
		data: {
			today: "2026-10-27",
			minimumLengthDays: 14,
			templates: [{ templateKey: "then-and-now", metricKeysByOwnerKind }],
			owners: [],
		},
	});

	it.each([
		[
			"Portfolios",
			{ Team: ["cycle-time"] },
			{ leaf: ["cycle-time"], upper: [] },
		],
		["Teams", { Portfolio: ["wip"] }, { leaf: [], upper: ["wip"] }],
	])(
		"offers no metric to %s when the server names none for them",
		async (_, offered, expected) => {
			mockedAxios.get.mockResolvedValueOnce(creationOptionsOffering(offered));

			const options = await subject.getCreationOptions();

			expect(options.templates[0].metricKeysByRole).toEqual(expected);
		},
	);

	it("refuses what creating a report needs when a metric is not named", async () => {
		mockedAxios.get.mockResolvedValueOnce(
			creationOptionsOffering({ Team: [5], Portfolio: [] }),
		);

		await expect(subject.getCreationOptions()).rejects.toBeInstanceOf(ApiError);
	});

	it("creates one report for several owners in one request and answers each owner's outcome in order", async () => {
		const report: INewReport = {
			templateKey: "then-and-now",
			name: ENGAGEMENT_START,
			shownMetricKeys: ["cycle-time"],
			thenAndNow: {
				thenEndDate: "2026-07-29",
				thenLengthDays: 90,
			},
		};
		mockedAxios.post.mockResolvedValueOnce({
			data: {
				outcomes: [
					{
						ownerKind: "Team",
						ownerLevel: 1,
						ownerId: 21,
						ownerName: "Zenith",
						status: "created",
						reportId: 501,
						code: null,
						earliestStart: null,
					},
					{
						ownerKind: "Portfolio",
						ownerLevel: 3,
						ownerId: 31,
						ownerName: null,
						status: "notCreated",
						reportId: null,
						code: "not-admin",
						earliestStart: null,
					},
				],
			},
		});

		const outcomes = await subject.createReportsInBulk({
			...report,
			owners: [
				{ ownerLevel: 1, ownerId: 21 },
				{ ownerLevel: 3, ownerId: 31 },
			],
		});

		expect(mockedAxios.post).toHaveBeenCalledWith("/reports/bulk", {
			...report,
			owners: [
				{ ownerLevel: 1, ownerId: 21 },
				{ ownerLevel: 3, ownerId: 31 },
			],
		});
		expect(outcomes).toEqual([
			{
				ownerLevel: 1,
				ownerId: 21,
				ownerName: "Zenith",
				status: "created",
				reportId: 501,
				code: undefined,
				earliestStart: null,
			},
			{
				ownerLevel: 3,
				ownerId: 31,
				ownerName: undefined,
				status: "notCreated",
				reportId: undefined,
				code: "not-admin",
				earliestStart: null,
			},
		]);
	});

	it("refuses an answer to a bulk run that names an outcome it does not know", async () => {
		mockedAxios.post.mockResolvedValueOnce({
			data: {
				outcomes: [
					{ ownerKind: "Team", ownerLevel: 1, ownerId: 21, status: "maybe" },
				],
			},
		});

		await expect(
			subject.createReportsInBulk({
				templateKey: "then-and-now",
				name: ENGAGEMENT_START,
				shownMetricKeys: ["cycle-time"],
				thenAndNow: {
					thenEndDate: "2026-07-29",
					thenLengthDays: 90,
				},
				owners: [{ ownerLevel: 1, ownerId: 21 }],
			}),
		).rejects.toBeInstanceOf(ApiError);
	});

	it("removes several reports in one request and answers one outcome per report", async () => {
		mockedAxios.post.mockResolvedValueOnce({
			data: {
				outcomes: [
					{ reportId: 801, status: "removed", code: null },
					{ reportId: 802, status: "removed", code: "already-gone" },
					{ reportId: 803, status: "notRemoved", code: "not-admin" },
				],
			},
		});

		const outcomes = await subject.removeReportsInBulk([801, 802, 803]);

		expect(mockedAxios.post).toHaveBeenCalledWith("/reports/bulk-removal", {
			reportIds: [801, 802, 803],
		});
		expect(outcomes).toEqual([
			{ reportId: 801, status: "removed", code: undefined },
			{ reportId: 802, status: "removed", code: "already-gone" },
			{ reportId: 803, status: "notRemoved", code: "not-admin" },
		]);
	});

	it("refuses an answer to a removal that names an outcome it does not know", async () => {
		mockedAxios.post.mockResolvedValueOnce({
			data: { outcomes: [{ reportId: 801, status: "maybe" }] },
		});

		await expect(subject.removeReportsInBulk([801])).rejects.toBeInstanceOf(
			ApiError,
		);
	});

	it("refuses a list that is not the shape the server promises", async () => {
		mockedAxios.get.mockResolvedValueOnce({
			data: { reports: [{ id: 1, name: null }] },
		});

		await expect(subject.getAllReports()).rejects.toBeInstanceOf(ApiError);
	});

	it("reads a report's notes on that unit's own level, for a unit two levels above the Teams", async () => {
		mockedAxios.get.mockResolvedValueOnce({ data: [] });

		await subject.getNotes(DIGITAL, 14);

		expect(mockedAxios.get).toHaveBeenCalledWith(
			"/levels/3/units/8/reports/14/notes",
		);
	});

	describe("the notes of a report", () => {
		const aNote = {
			id: 7,
			text: "Team grew to 9",
			createdAt: "2026-10-03T08:00:00Z",
			createdOn: "2026-10-03",
			authorDisplayName: "Ann",
			canModify: true,
		};

		it("reads the notes of a Team's report", async () => {
			mockedAxios.get.mockResolvedValueOnce({ data: [aNote] });

			const notes = await subject.getNotes(LIGHTSPEED, ENGAGEMENT_START_ID);

			expect(mockedAxios.get).toHaveBeenCalledWith(
				"/levels/1/units/1/reports/42/notes",
			);
			expect(notes).toEqual([aNote]);
		});

		it("adds a note to a Portfolio's report with the text as typed", async () => {
			mockedAxios.post.mockResolvedValueOnce({ data: aNote });

			const saved = await subject.addNote(
				APOLLO,
				ENGAGEMENT_START_ID,
				"  Team grew to 9  ",
			);

			expect(mockedAxios.post).toHaveBeenCalledWith(
				"/levels/2/units/3/reports/42/notes",
				{ text: "  Team grew to 9  " },
			);
			expect(saved).toEqual(aNote);
		});

		it("saves a changed note under its own id", async () => {
			const changed = { ...aNote, text: "Team grew to 12" };
			mockedAxios.put.mockResolvedValueOnce({ data: changed });

			const saved = await subject.updateNote(
				LIGHTSPEED,
				ENGAGEMENT_START_ID,
				7,
				"Team grew to 12",
			);

			expect(mockedAxios.put).toHaveBeenCalledWith(
				"/levels/1/units/1/reports/42/notes/7",
				{ text: "Team grew to 12" },
			);
			expect(saved).toEqual(changed);
		});

		it("deletes a note under its own id", async () => {
			mockedAxios.delete.mockResolvedValueOnce({ status: 204 });

			await subject.deleteNote(APOLLO, ENGAGEMENT_START_ID, 7);

			expect(mockedAxios.delete).toHaveBeenCalledWith(
				"/levels/2/units/3/reports/42/notes/7",
			);
		});

		it("hands a refused note on as an ApiError carrying the reason's code", async () => {
			mockedAxios.isAxiosError.mockReturnValue(true);
			mockedAxios.post.mockRejectedValueOnce({
				message: "Bad Request",
				response: { status: 400, data: { code: "note-text-missing" } },
			});

			await expect(
				subject.addNote(LIGHTSPEED, ENGAGEMENT_START_ID, ""),
			).rejects.toMatchObject({ code: 400, problemCode: "note-text-missing" });
		});

		it("refuses notes that are not the shape the server promises", async () => {
			mockedAxios.get.mockResolvedValueOnce({ data: [{ id: "seven" }] });

			await expect(
				subject.getNotes(LIGHTSPEED, ENGAGEMENT_START_ID),
			).rejects.toBeInstanceOf(Error);
		});
	});
});
