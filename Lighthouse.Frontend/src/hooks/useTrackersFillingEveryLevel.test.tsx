import { renderHook, waitFor } from "@testing-library/react";
import type React from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { IWorkTrackingSystemConnection } from "../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockWorkTrackingSystemService,
} from "../tests/MockApiServiceProvider";
import { useTrackersFillingEveryLevel } from "./useTrackersFillingEveryLevel";

const supported = (
	workTrackingSystem: string,
	highestFillablePlace?: number,
): IWorkTrackingSystemConnection =>
	({
		workTrackingSystem,
		highestFillablePlace,
	}) as IWorkTrackingSystemConnection;

const rendered = (read: () => Promise<IWorkTrackingSystemConnection[]>) => {
	const service = createMockWorkTrackingSystemService();
	service.getWorkTrackingSystems = vi.fn(read);
	const wrapper = ({ children }: { children: React.ReactNode }) => (
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				workTrackingSystemService: service,
			})}
		>
			{children}
		</ApiServiceContext.Provider>
	);
	return {
		service,
		...renderHook(() => useTrackersFillingEveryLevel(), { wrapper }),
	};
};

describe("useTrackersFillingEveryLevel", () => {
	afterEach(() => {
		vi.restoreAllMocks();
	});

	it("is unsettled with no trackers until the supported trackers are read, then names those that fill every level", async () => {
		const { result } = rendered(async () => [
			supported("Jira"),
			supported("Linear", 2),
		]);

		expect(result.current).toEqual({ settled: false, trackers: undefined });
		await waitFor(() => expect(result.current.settled).toBe(true));
		expect(result.current.trackers).toEqual(["Jira"]);
	});

	it("settles with no list, and reports why, when the supported trackers cannot be read", async () => {
		const error = vi.spyOn(console, "error").mockImplementation(() => {});
		const failure = new Error("down");
		const { result } = rendered(() => Promise.reject(failure));

		await waitFor(() => expect(result.current.settled).toBe(true));
		expect(result.current.trackers).toBeUndefined();
		expect(error).toHaveBeenCalledWith(
			"Error reading the supported trackers",
			failure,
		);
	});

	it("does not answer after it was unmounted", async () => {
		let release: (value: IWorkTrackingSystemConnection[]) => void = () => {};
		const { result, unmount, service } = rendered(
			() => new Promise((resolve) => (release = resolve)),
		);
		await waitFor(() =>
			expect(service.getWorkTrackingSystems).toHaveBeenCalledTimes(1),
		);

		unmount();
		release([supported("Jira")]);
		await Promise.resolve();
		await Promise.resolve();

		expect(result.current).toEqual({ settled: false, trackers: undefined });
	});
});
