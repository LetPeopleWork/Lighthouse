import { describe, expect, it, vi } from "vitest";
import { askAgainIfMissing, fetchedAtOf, freshAnswerOf } from "./printedRead";

const OPENED = 1_000;

const aRead = (
	data: string | undefined,
	dataUpdatedAt: number,
	isError = false,
) => ({
	data,
	dataUpdatedAt,
	isError,
	refetch: vi.fn(() => Promise.reject(new Error("the network dropped"))),
});

describe("a read the PDF is made from", () => {
	// The query library answers 0 for the time of an answer it never had.
	it("has no time of arrival while there is no answer", () => {
		expect(fetchedAtOf(aRead(undefined, 0))).toBeNull();
		expect(fetchedAtOf(aRead("the notes", 1_200))).toBe(1_200);
	});

	it("hands on only an answer that arrived after the page opened", () => {
		expect(freshAnswerOf(aRead("the notes", OPENED), OPENED)).toBe("the notes");
		expect(
			freshAnswerOf(aRead("older notes", OPENED - 1), OPENED),
		).toBeUndefined();
	});

	it.each([
		["failed, though an answer is in", aRead("the notes", OPENED, true), 1],
		["never answered", aRead(undefined, 0), 1],
		["holds only an older answer", aRead("older notes", OPENED - 1), 1],
		["is in", aRead("the notes", OPENED), 0],
	])("is asked for again on Retry as needed when it %s", (_, read, times) => {
		askAgainIfMissing(read, OPENED);

		expect(read.refetch).toHaveBeenCalledTimes(times);
	});
});
