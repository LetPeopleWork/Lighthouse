import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import { createElement, type ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import type { IFeature } from "../../../models/Feature";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import type { ICumulativeStateTimeItemRow } from "../../../models/Metrics/CumulativeStateTimeItems";
import type { IWorkItem } from "../../../models/WorkItem";
import { useStateDrillDown } from "../../../modules/flow-metrics/charts/timePerState/useStateDrillDown";
import type { IMetricsService } from "../../../services/Api/MetricsService";

type AnyMetricsService = IMetricsService<IWorkItem | IFeature>;

const START = new Date(2026, 6, 1);
const END = new Date(2026, 6, 30);
function ownerWithId(id: number): IFeatureOwner {
	return {
		id,
		name: `Owner ${id}`,
		lastUpdated: new Date(2026, 5, 1),
	} as IFeatureOwner;
}

describe("the Work Items behind a state bar the reader clicks", () => {
	const rows: ICumulativeStateTimeItemRow[] = [
		{
			workItemId: 11,
			referenceId: "ABC-11",
			title: "Slow login",
			type: "Bug",
			state: "Doing",
			stateCategory: "Doing",
			url: "https://tracker.example/ABC-11",
			daysContributed: 1.26,
		},
		{
			workItemId: 12,
			referenceId: "ABC-12",
			title: "Fast logout",
			type: "Story",
			state: "Doing",
			stateCategory: "Doing",
			url: null,
			daysContributed: 2.04,
		},
	];

	interface DrillProps {
		selectedItemIds: number[];
	}

	function drillDownFor(ownerType: "team" | "portfolio") {
		const answer = vi.fn().mockResolvedValue({ state: "Doing", items: rows });
		const metricsService = {
			getCumulativeStateTimeItemsForTeam:
				ownerType === "team" ? answer : vi.fn(),
			getCumulativeStateTimeItemsForPortfolio:
				ownerType === "portfolio" ? answer : vi.fn(),
		} as unknown as AnyMetricsService;
		const queryClient = new QueryClient({
			defaultOptions: { queries: { retry: false } },
		});
		const rendered = renderHook(
			({ selectedItemIds }: DrillProps) =>
				useStateDrillDown({
					metricsService,
					ownerType,
					entity: ownerWithId(7),
					startDate: START,
					endDate: END,
					selectedItemIds,
				}),
			{
				initialProps: { selectedItemIds: [] as number[] },
				wrapper: ({ children }: { children: ReactNode }) =>
					createElement(QueryClientProvider, { client: queryClient }, children),
			},
		);
		return { answer, ...rendered };
	}

	it.each(["team", "portfolio"] as const)(
		"lists the rows the %s's service returns, with their days rounded to one decimal",
		async (ownerType) => {
			const { result, answer } = drillDownFor(ownerType);
			expect(answer).not.toHaveBeenCalled();
			expect(result.current.drillDownOpen).toBe(false);

			act(() => result.current.onBarClick("Doing"));

			await waitFor(() => expect(result.current.drillDownStatus).toBe("ready"));
			expect(result.current.drillDownOpen).toBe(true);
			expect(result.current.drillDownState).toBe("Doing");
			expect(answer).toHaveBeenCalledTimes(1);
			expect(answer).toHaveBeenCalledWith(7, "Doing", START, END, undefined);
			expect(result.current.drillDownWorkItems).toHaveLength(2);
			expect(result.current.drillDownWorkItems[0]).toMatchObject({
				id: 11,
				referenceId: "ABC-11",
				name: "Slow login",
				type: "Bug",
				state: "Doing",
				stateCategory: "Doing",
				url: "https://tracker.example/ABC-11",
			});
			const [first, second] = result.current.drillDownWorkItems;
			expect(result.current.drillDownDaysColumn.daysFor(first)).toBe(1.3);
			expect(result.current.drillDownDaysColumn.daysFor(second)).toBe(2);
			expect(
				result.current.drillDownDaysColumn.daysFor({ id: 999 } as IWorkItem),
			).toBe(0);

			act(() => result.current.onClose());

			expect(result.current.drillDownOpen).toBe(false);
		},
	);

	it("asks again with the new Work Item selection when the selection changes while a state is open", async () => {
		const { result, answer, rerender } = drillDownFor("team");
		act(() => result.current.onBarClick("Doing"));
		await waitFor(() => expect(result.current.drillDownStatus).toBe("ready"));

		rerender({ selectedItemIds: [11, 12] });

		await waitFor(() => expect(answer).toHaveBeenCalledTimes(2));
		expect(answer).toHaveBeenLastCalledWith(7, "Doing", START, END, [11, 12]);
	});
});
