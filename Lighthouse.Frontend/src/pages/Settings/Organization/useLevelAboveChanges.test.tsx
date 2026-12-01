import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook } from "@testing-library/react";
import type React from "react";
import { describe, expect, it, vi } from "vitest";
import { pageFreshQueryKey } from "../../../hooks/pageFreshQueryKey";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockTerminologyService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { useLevelAboveChanges } from "./useLevelAboveChanges";

vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => vi.fn(),
}));

const portfolioListsAskedAgain = (invalidate: {
	mock: { calls: unknown[][] };
}): number =>
	invalidate.mock.calls.filter(
		(call) =>
			JSON.stringify(
				(call[0] as { queryKey?: unknown } | undefined)?.queryKey,
			) === JSON.stringify(pageFreshQueryKey(["portfolios"])),
	).length;

const theChanges = () => {
	const queryClient = new QueryClient();
	const invalidate = vi.spyOn(queryClient, "invalidateQueries");
	const levelService = createMockLevelService();
	const terminologyService = createMockTerminologyService();
	const askForTheLevelsAgain = vi.fn();
	const wrapper = ({ children }: { children: React.ReactNode }) => (
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					levelService,
					terminologyService,
					updateSubscriptionService: createMockUpdateSubscriptionService(),
				})}
			>
				<TerminologyProvider>{children}</TerminologyProvider>
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);
	const { result } = renderHook(
		() => useLevelAboveChanges(true, askForTheLevelsAgain),
		{ wrapper },
	);
	return {
		result,
		invalidate,
		levelService,
		terminologyService,
		askForTheLevelsAgain,
	};
};

/** Removing or adding back the level above changes which Portfolios exist to show, so every Portfolio list asks again. */
describe("useLevelAboveChanges", () => {
	it("asks the Portfolios again after the level above is removed", async () => {
		const { result, invalidate } = theChanges();

		await act(() => result.current.removeTheLevel());

		expect(portfolioListsAskedAgain(invalidate)).toBe(1);
	});

	it("asks the Portfolios again after the level above is added back", async () => {
		const { result, invalidate } = theChanges();

		act(() => {
			result.current.adding?.add();
		});

		await vi.waitFor(() =>
			expect(portfolioListsAskedAgain(invalidate)).toBe(1),
		);
	});

	it("reads the words and the levels again after the level above is removed", async () => {
		const { result, terminologyService, askForTheLevelsAgain } = theChanges();
		await vi.waitFor(() =>
			expect(terminologyService.getAllTerminology).toHaveBeenCalledTimes(1),
		);

		await act(() => result.current.removeTheLevel());

		expect(askForTheLevelsAgain).toHaveBeenCalledTimes(1);
		await vi.waitFor(() =>
			expect(
				vi.mocked(terminologyService.getAllTerminology).mock.calls.length,
			).toBeGreaterThan(1),
		);
	});

	it("marks a removal as saving once a level is picked to remove", () => {
		const { result } = theChanges();
		expect(result.current.removal?.isSaving).toBe(false);

		act(() => {
			result.current.removal?.onRemove({
				level: "Portfolio",
				ordinal: 2,
				unitSingular: "Portfolio",
				unitPlural: "Portfolios",
				itemSingular: "Feature",
				itemPlural: "Features",
			});
		});

		expect(result.current.removal?.isSaving).toBe(true);
	});

	it.each([
		[
			"a refusal because the level holds units",
			new ApiError(
				409,
				"holds units",
				undefined,
				undefined,
				"level-holds-units",
			),
			1,
		],
		[
			"another refusal",
			new ApiError(
				409,
				"changed",
				undefined,
				undefined,
				"level-changed-meanwhile",
			),
			0,
		],
		[
			"a failure that is no refusal of the server",
			Object.assign(new Error("offline"), { problemCode: "level-holds-units" }),
			0,
		],
	])(
		"after %s passes it on and asks the levels again only for a level that holds units",
		async (_, failure, timesAskedAgain) => {
			const { result, levelService, askForTheLevelsAgain } = theChanges();
			vi.mocked(levelService.removeLevelAbove).mockRejectedValueOnce(failure);

			await expect(act(() => result.current.removeTheLevel())).rejects.toBe(
				failure,
			);

			expect(askForTheLevelsAgain).toHaveBeenCalledTimes(timesAskedAgain);
		},
	);

	it("reads the words and the levels again after the level above is added back", async () => {
		const { result, terminologyService, askForTheLevelsAgain } = theChanges();
		await vi.waitFor(() =>
			expect(terminologyService.getAllTerminology).toHaveBeenCalledTimes(1),
		);

		act(() => {
			result.current.adding?.add();
		});

		await vi.waitFor(() =>
			expect(askForTheLevelsAgain).toHaveBeenCalledTimes(1),
		);
		await vi.waitFor(() =>
			expect(
				vi.mocked(terminologyService.getAllTerminology).mock.calls.length,
			).toBeGreaterThan(1),
		);
	});

	it("shows no failure before an add, the failure once an add fails, and none while the next add is on its way", async () => {
		const { result, levelService } = theChanges();
		expect(result.current.adding?.addFailed).toBe(false);
		vi.mocked(levelService.addLevelAbove).mockRejectedValueOnce(
			new Error("offline"),
		);

		act(() => {
			result.current.adding?.add();
		});
		await vi.waitFor(() => expect(result.current.adding?.addFailed).toBe(true));

		vi.mocked(levelService.addLevelAbove).mockReturnValueOnce(
			new Promise<void>(() => {}),
		);
		act(() => {
			result.current.adding?.add();
		});

		expect(result.current.adding?.isAdding).toBe(true);
		expect(result.current.adding?.addFailed).toBe(false);
	});
});
