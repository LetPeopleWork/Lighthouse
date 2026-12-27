import {
	type QueryClient,
	QueryClientProvider,
	type QueryKey,
} from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import { createElement, type ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { deferred } from "../../../../tests/HeldMetricsService";
import { aQueryClient } from "../../../../tests/ReportPrintTestKit";
import {
	LIGHTSPEED,
	theEngagementStartReport,
} from "../../../../tests/ReportsTestKit";
import type { IReportNote } from "../../models/ReportNote";
import { printedNotesQueryKeyOf, reportNotesQueryKeyOf } from "../reportOwner";
import type { PrintReadPort } from "./printReadPort";
import { useNotesToPrint } from "./useNotesToPrint";

const REPORT = theEngagementStartReport({ notesInPdf: "WITH_NAMES" });
const ON_SCREEN = reportNotesQueryKeyOf(LIGHTSPEED, REPORT.id);
const PRINTED = printedNotesQueryKeyOf(LIGHTSPEED, REPORT.id);

const noteSaying = (text: string): IReportNote => ({
	id: 1,
	text,
	createdOn: "2026-10-02",
	lastEditedOn: null,
	authorDisplayName: "Ann",
	canModify: true,
});

const AN_OLDER_LIST = [noteSaying("Two people will join soon.")];
const THE_LIST_NOW = [noteSaying("Two people joined.")];

const aCacheHolding = (key: QueryKey): QueryClient => {
	const cache = aQueryClient();
	cache.setQueryData(key, AN_OLDER_LIST, { updatedAt: Date.now() - 60_000 });
	return cache;
};

/** The PDF being prepared, with its own read of the notes held back until the test answers it. */
const preparingAPdfWith = (cache: QueryClient) => {
	const answer = deferred<IReportNote[]>();
	const getNotes = vi.fn(() => answer.promise);
	const reads = { getNotes } as unknown as PrintReadPort;
	const openedAt = Date.now();
	const { result } = renderHook(
		() => useNotesToPrint(LIGHTSPEED, REPORT.id, REPORT, reads, openedAt),
		{
			wrapper: ({ children }: { children: ReactNode }) =>
				createElement(QueryClientProvider, { client: cache }, children),
		},
	);
	return { answer, getNotes, result };
};

describe("the notes a PDF prints", () => {
	it("are those the PDF read itself, not a list a note was just added to on screen", async () => {
		const cache = aCacheHolding(ON_SCREEN);
		const { answer, result } = preparingAPdfWith(cache);

		await actAndSettle(() => {
			cache.setQueryData(ON_SCREEN, [...AN_OLDER_LIST]);
		});
		// The query library tells its readers a turn later.
		await act(() => new Promise((settle) => setTimeout(settle)));
		expect(result.current.notes).toBeUndefined();

		answer.resolve(THE_LIST_NOW);
		await waitFor(() => expect(result.current.notes).toEqual(THE_LIST_NOW));
	});

	it("are read again for every PDF, never those an earlier one read", async () => {
		const { answer, getNotes, result } = preparingAPdfWith(
			aCacheHolding(PRINTED),
		);
		expect(result.current.notes).toBeUndefined();

		answer.resolve(THE_LIST_NOW);
		await waitFor(() => expect(result.current.notes).toEqual(THE_LIST_NOW));
		expect(getNotes).toHaveBeenCalledTimes(1);
	});

	it("leave the notes on screen as they are when they cannot be read", async () => {
		const cache = aCacheHolding(ON_SCREEN);
		const { answer, result } = preparingAPdfWith(cache);
		expect(cache.getQueryState(ON_SCREEN)?.fetchStatus).toBe("idle");

		answer.reject(new Error("the network dropped"));
		await waitFor(() => expect(result.current.read.error).not.toBeNull());

		expect(cache.getQueryState(ON_SCREEN)).toMatchObject({
			status: "success",
			error: null,
			data: AN_OLDER_LIST,
		});
	});
});
