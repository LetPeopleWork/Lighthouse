import { QueryClient, useQuery } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import {
	february,
	january,
	leafUnit,
	surroundings,
} from "../../../tests/flowMetricsHarness";
import type { DayRange } from "./metricRead";
import { filteredThroughputRead, throughputRead } from "./throughputRead";

const askGraphQl = vi.hoisted(() => vi.fn());
vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl }));

const closedInTheMonth = (from: string) => ({
	total: Number(from.slice(5, 7)),
	days: [],
	items: [],
	blackoutDays: [],
});

beforeEach(() => {
	askGraphQl.mockReset();
	askGraphQl.mockImplementation(async (_document, { from }: DayRange) => ({
		unit: { flowMetrics: { throughput: closedInTheMonth(from) } },
	}));
});

describe("A read of a metric", () => {
	it.each([
		["everything", throughputRead, "UNFILTERED"],
		["what the filter lets through", filteredThroughputRead, "FILTERED"],
	])("asks for %s of the unit in the range", async (_what, read, view) => {
		await read.live(leafUnit, january).queryFn();

		expect(askGraphQl).toHaveBeenCalledExactlyOnceWith(expect.anything(), {
			level: 1,
			number: 7,
			from: "2026-01-01",
			to: "2026-01-10",
			view,
		});
	});

	it("fails for a unit that is gone, and says which", async () => {
		const logged = vi.spyOn(console, "error").mockImplementation(() => {});
		askGraphQl.mockResolvedValue({ unit: null });

		await expect(
			throughputRead.live(leafUnit, january).queryFn(),
		).rejects.toThrow("There is no unit 7 on level 1.");
		logged.mockRestore();
	});
});

describe("A read for a printed page", () => {
	const client = () => new QueryClient();
	const print = (queryClient: QueryClient, ...ranges: DayRange[]) =>
		renderHook(
			() =>
				ranges.map(
					// The number of ranges never changes while the page is there.
					(range) =>
						useQuery(throughputRead.print(leafUnit, range)).data?.total,
				),
			{ wrapper: surroundings(queryClient) },
		).result;

	it("asks the server again although the same answer is on screen", async () => {
		const queryClient = client();
		const first = print(queryClient, january);
		await waitFor(() => expect(first.current).toEqual([1]));

		print(queryClient, january);

		await waitFor(() => expect(askGraphQl).toHaveBeenCalledTimes(2));
	});

	it("keeps the answers of two ranges on one page apart", async () => {
		const page = print(client(), january, february);

		await waitFor(() => expect(page.current).toEqual([1, 2]));
	});
});
