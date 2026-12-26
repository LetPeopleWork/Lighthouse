import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IReportOwner } from "./models/Report";
import { ReportsApi } from "./ReportsApi";
import notAllowed from "./samples/not-allowed-answer.json";
import answers from "./samples/report-notes-answers.json";
import { refusalCopyOf } from "./unit/reportNoteRefusalCopy";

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
const COULD_NOT_SAVE = "This note couldn't be saved. Try again.";

type Notes = {
	getNotes: (owner: IReportOwner, reportId: number) => Promise<unknown>;
	addNote: (
		owner: IReportOwner,
		reportId: number,
		text: string,
	) => Promise<unknown>;
	updateNote: (
		owner: IReportOwner,
		reportId: number,
		noteId: number,
		text: string,
	) => Promise<unknown>;
	deleteNote: (
		owner: IReportOwner,
		reportId: number,
		noteId: number,
	) => Promise<unknown>;
};

/** What the call answered, or what it failed with, so a failure shows as a different answer. */
const asking = (call: (api: Notes) => Promise<unknown>): Promise<unknown> =>
	Promise.resolve()
		.then(() => call(new ReportsApi() as unknown as Notes))
		.catch((error: unknown) => error);

const sentVariables = () =>
	server.mock.calls.map(([config]) => JSON.parse(config.data).variables);

const read = (api: Notes) => api.getNotes(CHECKOUT, 4);
const add = (api: Notes) => api.addNote(CHECKOUT, 4, "  Team grew to 9  ");
const change = (api: Notes) =>
	api.updateNote(CHECKOUT, 4, 1, "Team grew to 12");
const remove = (api: Notes) => api.deleteNote(CHECKOUT, 4, 1);

describe("The notes of a report", () => {
	beforeEach(() => {
		server.mockReset();
	});

	it("reads them as the screens know them", async () => {
		theServerAnswers(answers.read);

		const notes = await asking(read);

		expect(notes).toStrictEqual(answers.read.data.unit.report.report.notes);
		expect(sentVariables()).toStrictEqual([{ ...UNIT, id: 4 }]);
	});

	it("adds a note with the text as typed and answers the saved one", async () => {
		theServerAnswers(answers.added);

		const saved = await asking(add);

		expect(saved).toStrictEqual(answers.added.data.addReportNote.note);
		expect(sentVariables()).toStrictEqual([
			{ unit: UNIT, reportId: 4, text: "  Team grew to 9  " },
		]);
	});

	it("saves a changed note and answers it", async () => {
		theServerAnswers(answers.changed);

		const saved = await asking(change);

		expect(saved).toStrictEqual(answers.changed.data.editReportNote.note);
		expect(sentVariables()).toStrictEqual([
			{ unit: UNIT, reportId: 4, noteId: 1, text: "Team grew to 12" },
		]);
	});

	it("deletes a note", async () => {
		theServerAnswers(answers.deleted);

		const answer = await asking(remove);

		expect(answer).toBeUndefined();
		expect(sentVariables()).toStrictEqual([
			{ unit: UNIT, reportId: 4, noteId: 1 },
		]);
	});

	it("words a refused note by the server's reason", async () => {
		theServerAnswers(answers.refused);

		const failure = await asking(add);

		expect(failure).toMatchObject({
			name: "ApiError",
			code: 400,
			problemCode: "note-text-missing",
		});
		expect(refusalCopyOf(failure)).toBe("A note needs some text.");
	});

	it("hands on a refused delete with the reason's code", async () => {
		theServerAnswers({
			data: {
				deleteReportNote: {
					refusal: { reason: "NOTE_NOT_YOURS", earliestStart: null },
				},
			},
		});

		const failure = await asking(remove);

		expect(failure).toMatchObject({
			name: "ApiError",
			code: 403,
			problemCode: "note-not-yours",
		});
	});

	it("answers not found for the notes of a report that is gone", async () => {
		theServerAnswers(answers.gone);

		const failure = await asking(read);

		expect(failure).toMatchObject({ name: "ApiError", code: 404 });
	});

	const changes = [
		{ request: "adding", call: add },
		{ request: "changing", call: change },
		{ request: "deleting", call: remove },
	];

	/** Asks while not allowed, then with the connection lost: each is asked once and fails in its own way. */
	const refusedThenLost = async (call: (api: Notes) => Promise<unknown>) => {
		theServerAnswers({ ...notAllowed, data: null });
		const notAllowedFailure = await asking(call);
		server.mockRejectedValue(new AxiosError("Network Error"));
		const lost = await asking(call);

		// A note that is sent again on its own could be written twice.
		expect(server).toHaveBeenCalledTimes(2);
		expect(notAllowedFailure).toMatchObject({
			name: "ApiError",
			code: 403,
			problemCode: "not-allowed",
		});
		expect(lost).toMatchObject({ name: "ApiError" });
		return [notAllowedFailure, lost];
	};

	it("asks once when reading is not allowed and once when the connection is lost", async () => {
		await refusedThenLost(read);
	});

	it.each(changes)(
		"keeps the general words when $request is not allowed or the connection is lost",
		async ({ call }) => {
			const failures = await refusedThenLost(call);

			expect(failures.map(refusalCopyOf)).toStrictEqual([
				COULD_NOT_SAVE,
				COULD_NOT_SAVE,
			]);
		},
	);
});
