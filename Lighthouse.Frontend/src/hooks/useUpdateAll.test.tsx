import { act, renderHook, waitFor } from "@testing-library/react";
import type React from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IApiServiceContext } from "../services/Api/ApiServiceContext";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import { useUpdateAll } from "./useUpdateAll";

const mockGlobalUpdateStatus = {
	hasActiveUpdates: false,
	activeCount: 0,
};

// Mock services
const mockOrganisationApi = {
	refreshEveryUnit: vi.fn(),
};

const mockUpdateSubscriptionService = {
	getGlobalUpdateStatus: vi.fn().mockResolvedValue({
		hasActiveUpdates: false,
		activeCount: 0,
	}),
	subscribeToAllUpdates: vi.fn().mockResolvedValue(undefined),
	unsubscribeFromAllUpdates: vi.fn().mockResolvedValue(undefined),
	subscribeToTeamUpdates: vi.fn(),
	unsubscribeFromTeamUpdates: vi.fn(),
	subscribeToFeatureUpdates: vi.fn(),
	unsubscribeFromFeatureUpdates: vi.fn(),
};

const mockApiServiceContext: IApiServiceContext = {
	organisationApi: mockOrganisationApi,
	updateSubscriptionService: mockUpdateSubscriptionService,
} as unknown as IApiServiceContext;

const TestWrapper: React.FC<{ children: React.ReactNode }> = ({ children }) => (
	<ApiServiceContext.Provider value={mockApiServiceContext}>
		{children}
	</ApiServiceContext.Provider>
);

describe("useUpdateAll", () => {
	beforeEach(() => {
		vi.clearAllMocks();
		mockOrganisationApi.refreshEveryUnit.mockResolvedValue(undefined);
		mockUpdateSubscriptionService.getGlobalUpdateStatus.mockResolvedValue(
			mockGlobalUpdateStatus,
		);
	});

	it("should fetch global update status on mount", async () => {
		renderHook(() => useUpdateAll(), {
			wrapper: TestWrapper,
		});

		await waitFor(() => {
			expect(
				mockUpdateSubscriptionService.getGlobalUpdateStatus,
			).toHaveBeenCalledOnce();
		});
	});

	it("should subscribe to global updates", async () => {
		renderHook(() => useUpdateAll(), {
			wrapper: TestWrapper,
		});

		await waitFor(() => {
			expect(
				mockUpdateSubscriptionService.subscribeToAllUpdates,
			).toHaveBeenCalledOnce();
		});
	});

	it("should trigger update services without manually setting status", async () => {
		const { result } = renderHook(() => useUpdateAll(), {
			wrapper: TestWrapper,
		});

		// Mock the status service to return active updates
		mockUpdateSubscriptionService.getGlobalUpdateStatus.mockResolvedValue({
			hasActiveUpdates: true,
			activeCount: 4,
		});

		const updatePromise = result.current.handleUpdateAll();

		// The hook should not set status manually anymore - it relies on backend
		expect(result.current.globalUpdateStatus.hasActiveUpdates).toBe(false);

		await updatePromise;

		// One request covers every level
		expect(mockOrganisationApi.refreshEveryUnit).toHaveBeenCalledOnce();
		await waitFor(() => {
			expect(result.current.globalUpdateStatus).toEqual({
				hasActiveUpdates: true,
				activeCount: 4,
			});
		});
	});

	it("clears the error of an earlier attempt when a new one succeeds", async () => {
		const consoleErrorSpy = vi
			.spyOn(console, "error")
			.mockImplementation(() => {});
		mockOrganisationApi.refreshEveryUnit.mockRejectedValueOnce(
			new Error("Update failed"),
		);
		const { result } = renderHook(() => useUpdateAll(), {
			wrapper: TestWrapper,
		});
		await act(() => result.current.handleUpdateAll());
		expect(result.current.hasError).toBe(true);

		await act(() => result.current.handleUpdateAll());

		expect(result.current.hasError).toBe(false);
		consoleErrorSpy.mockRestore();
	});

	it("should handle global update status errors gracefully", async () => {
		const consoleErrorSpy = vi
			.spyOn(console, "error")
			.mockImplementation(() => {});
		mockUpdateSubscriptionService.getGlobalUpdateStatus.mockRejectedValue(
			new Error("Service error"),
		);

		const { result } = renderHook(() => useUpdateAll(), {
			wrapper: TestWrapper,
		});

		await waitFor(() => {
			expect(consoleErrorSpy).toHaveBeenCalledWith(
				"Error fetching global update status:",
				expect.any(Error),
			);
		});

		expect(result.current.hasError).toBe(false); // Should not set hasError for status fetch failures

		consoleErrorSpy.mockRestore();
	});

	it("should handle update operation errors", async () => {
		const consoleErrorSpy = vi
			.spyOn(console, "error")
			.mockImplementation(() => {});
		mockOrganisationApi.refreshEveryUnit.mockRejectedValue(
			new Error("Update error"),
		);

		const { result } = renderHook(() => useUpdateAll(), {
			wrapper: TestWrapper,
		});

		await result.current.handleUpdateAll();

		await waitFor(() => {
			expect(result.current.hasError).toBe(true);
		});
		expect(consoleErrorSpy).toHaveBeenCalledWith(
			"Error updating every level:",
			expect.any(Error),
		);

		consoleErrorSpy.mockRestore();
	});

	it("should cleanup global subscription on unmount", async () => {
		const { unmount } = renderHook(() => useUpdateAll(), {
			wrapper: TestWrapper,
		});

		await waitFor(() => {
			expect(
				mockUpdateSubscriptionService.subscribeToAllUpdates,
			).toHaveBeenCalledOnce();
		});

		unmount();

		expect(
			mockUpdateSubscriptionService.unsubscribeFromAllUpdates,
		).toHaveBeenCalledOnce();
	});
});
