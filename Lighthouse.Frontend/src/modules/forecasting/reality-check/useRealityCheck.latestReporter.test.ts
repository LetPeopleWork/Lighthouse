import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { useRealityCheck } from "./useRealityCheck";

// The reporter changes once the browser has answered whether usage may be sent.
const usage = vi.hoisted(() => ({ report: vi.fn() }));

vi.mock("../../../services/UsageData/usageDataReporter", () => ({
	useUsageDataReporter: () => usage.report,
}));

vi.mock("../reads/realityCheckRead", () => ({
	askRealityCheck: () => Promise.resolve({}),
}));

describe("The use of the reality check", () => {
	it("is reported through the latest reporter, not the one from when the tab opened", async () => {
		const whenTheTabOpened = usage.report;
		const { result, rerender } = renderHook(() =>
			useRealityCheck(42, undefined),
		);
		const latest = vi.fn();
		usage.report = latest;
		rerender();

		await act(async () => result.current.openAndRun());

		expect(latest).toHaveBeenCalledTimes(1);
		expect(whenTheTabOpened).not.toHaveBeenCalled();
	});
});
