import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IDatabaseOperationStatus } from "../../../models/DatabaseManagement/DatabaseManagementTypes";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import DatabaseManagementSettings from "./DatabaseManagementSettings";

const databaseManagementService = {
	getStatus: vi.fn(),
	createBackup: vi.fn(),
	downloadBackupArtifact: vi.fn(),
	restoreBackup: vi.fn(),
	clearDatabase: vi.fn(),
	getOperationStatus: vi.fn(),
};

const completed: IDatabaseOperationStatus = {
	operationId: "op-restore",
	operationType: "Restore",
	state: "Completed",
	failureReason: null,
};

const failed = (
	failureReason: string | null,
	failureCode: IDatabaseOperationStatus["failureCode"] = null,
): IDatabaseOperationStatus => ({
	...completed,
	state: "Failed",
	failureReason,
	failureCode,
});

const successMessage =
	"Restore completed successfully. Your data has been restored.";

const chooseABackup = async (user: ReturnType<typeof userEvent.setup>) => {
	await user.upload(
		await screen.findByTestId("restore-file-input"),
		new File(["backup"], "lighthouse-backup.zip", { type: "application/zip" }),
	);
	await user.type(screen.getByTestId("restore-password"), "backupPw1");
};

const restore = (user: ReturnType<typeof userEvent.setup>) =>
	user.click(screen.getByTestId("restore-button"));

vi.mock("../../../hooks/useWords", () => ({
	useWords: () => ({ everyUnit: undefined }),
}));

describe("DatabaseManagementSettings from one restore to the next", () => {
	beforeEach(() => {
		databaseManagementService.restoreBackup.mockReset();
		databaseManagementService.getStatus.mockResolvedValue({
			provider: "sqlite",
			isOperationBlocked: false,
			blockedReason: null,
			isToolingAvailable: true,
			toolingGuidanceMessage: null,
			toolingGuidanceUrl: null,
			activeOperation: null,
		});
		render(
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({ databaseManagementService })}
			>
				<DatabaseManagementSettings />
			</ApiServiceContext.Provider>,
		);
	});

	it("empties the form after a restore, and takes the success message away when the next one starts", async () => {
		const user = userEvent.setup();
		databaseManagementService.restoreBackup
			.mockResolvedValueOnce(completed)
			.mockResolvedValueOnce(failed("The disk is full."));

		await chooseABackup(user);
		await restore(user);

		expect(await screen.findByText(successMessage)).toBeInTheDocument();
		expect(screen.getByTestId("restore-password")).toHaveValue("");
		expect(screen.getByText("Choose Backup File")).toBeInTheDocument();
		// An input that keeps its file does not react when the same file is chosen again.
		expect(
			screen.getByTestId<HTMLInputElement>("restore-file-input").files,
		).toHaveLength(0);

		await chooseABackup(user);
		await restore(user);

		expect(await screen.findByText("The disk is full.")).toBeInTheDocument();
		expect(screen.queryByText(successMessage)).not.toBeInTheDocument();
	});

	it("takes the last error away when the next restore ends in a question, and does not show the question as an error", async () => {
		const user = userEvent.setup();
		databaseManagementService.restoreBackup
			.mockResolvedValueOnce(failed("The disk is full."))
			.mockResolvedValueOnce(
				failed("It cannot be verified.", "BackupNotVerifiable"),
			);

		await chooseABackup(user);
		await restore(user);
		expect(await screen.findByText("The disk is full.")).toBeInTheDocument();
		await waitFor(() =>
			expect(screen.getByTestId("restore-button")).toBeEnabled(),
		);
		await restore(user);

		expect(
			await screen.findByRole("dialog", {
				name: "This backup cannot be verified",
			}),
		).toBeInTheDocument();
		expect(screen.queryByText("The disk is full.")).not.toBeInTheDocument();
		expect(screen.getAllByText("It cannot be verified.")).toHaveLength(1);
	});

	it("still says that a restore failed when no reason came with it", async () => {
		const user = userEvent.setup();
		databaseManagementService.restoreBackup.mockResolvedValueOnce(failed(null));

		await chooseABackup(user);
		await restore(user);

		expect(await screen.findByText("Restore failed.")).toBeInTheDocument();
	});
});
