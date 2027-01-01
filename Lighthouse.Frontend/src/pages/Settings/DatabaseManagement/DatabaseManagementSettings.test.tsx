import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type {
	IDatabaseCapabilityStatus,
	IDatabaseOperationStatus,
	IRestoreConfirmations,
} from "../../../models/DatabaseManagement/DatabaseManagementTypes";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import DatabaseManagementSettings from "./DatabaseManagementSettings";

vi.mock("../../../hooks/useWords", () => ({
	useWords: () => ({ everyUnit: undefined }),
}));

describe("DatabaseManagementSettings", () => {
	const mockDatabaseManagementService = {
		getStatus: vi.fn(),
		createBackup: vi.fn(),
		downloadBackupArtifact: vi.fn(),
		restoreBackup: vi.fn(),
		clearDatabase: vi.fn(),
		getOperationStatus: vi.fn(),
	};

	const mockApiContext = createMockApiServiceContext({
		databaseManagementService: mockDatabaseManagementService,
	});

	const defaultStatus: IDatabaseCapabilityStatus = {
		provider: "sqlite",
		isOperationBlocked: false,
		blockedReason: null,
		isToolingAvailable: true,
		toolingGuidanceMessage: null,
		toolingGuidanceUrl: null,
		activeOperation: null,
	};

	beforeEach(() => {
		vi.clearAllMocks();
		// A restore answer queued by a test that stopped early must not reach the next test.
		mockDatabaseManagementService.restoreBackup.mockReset();
		mockDatabaseManagementService.getStatus.mockResolvedValue(defaultStatus);
	});

	const renderComponent = () =>
		render(
			<ApiServiceContext.Provider value={mockApiContext}>
				<DatabaseManagementSettings />
			</ApiServiceContext.Provider>,
		);

	it("renders Database Management heading", async () => {
		renderComponent();

		await waitFor(() => {
			expect(screen.getByText("Database Management")).toBeInTheDocument();
		});
	});

	it("renders provider info from capability status", async () => {
		renderComponent();

		await waitFor(() => {
			expect(screen.getByText(/sqlite/i)).toBeInTheDocument();
		});
	});

	it("says in Backup and Restore that a backup does not carry the encryption key and is checked before restoring", async () => {
		renderComponent();

		await waitFor(() => {
			expect(screen.getByText("Backup")).toBeInTheDocument();
		});
		expect(screen.getByText("Restore")).toBeInTheDocument();
		expect(
			screen.getByText(
				"The backup does not contain this installation's encryption key. Its stored credentials can only be read by an installation that uses the same key.",
			),
		).toBeInTheDocument();
		expect(
			screen.getByText(
				"Before it changes anything, Lighthouse checks that this installation's encryption key can read the backup's stored credentials.",
			),
		).toBeInTheDocument();
	});

	const reasonTheBackupCannotBeVerified =
		"It was made by an older version of Lighthouse, which did not protect backups against changes. Nothing has been changed yet.";

	const reasonNoCredentialCanBeRead =
		"None of the stored credentials in this backup can be read with this installation's encryption key. Nothing has been changed.";

	const restoreThatStopped = (
		failureCode: IDatabaseOperationStatus["failureCode"],
		failureReason: string,
	): IDatabaseOperationStatus => ({
		operationId: "op-restore",
		operationType: "Restore",
		state: "Failed",
		failureReason,
		failureCode,
	});

	const askAboutTheOldBackup = restoreThatStopped(
		"BackupNotVerifiable",
		reasonTheBackupCannotBeVerified,
	);

	const askAboutTheCredentials = restoreThatStopped(
		"CredentialsUnreadable",
		reasonNoCredentialCanBeRead,
	);

	const completedRestore: IDatabaseOperationStatus = {
		operationId: "op-restore",
		operationType: "Restore",
		state: "Completed",
		failureReason: null,
	};

	const chosenFile = new File(["backup"], "lighthouse-backup.zip", {
		type: "application/zip",
	});
	const chosenPassword = "backupPw1";

	const restoreTheBackup = async (user: ReturnType<typeof userEvent.setup>) => {
		await user.upload(
			await screen.findByTestId("restore-file-input"),
			chosenFile,
		);
		await user.type(screen.getByTestId("restore-password"), chosenPassword);
		await user.click(screen.getByTestId("restore-button"));
	};

	const answerTheNextRestoreLater = () => {
		let answer: (status: IDatabaseOperationStatus) => void = () => {};
		mockDatabaseManagementService.restoreBackup.mockReturnValueOnce(
			new Promise<IDatabaseOperationStatus>((resolve) => {
				answer = resolve;
			}),
		);
		return (status: IDatabaseOperationStatus) => answer(status);
	};

	const clickOutside = (
		user: ReturnType<typeof userEvent.setup>,
		dialog: HTMLElement,
	) => user.click(dialog.parentElement as HTMLElement);

	const expectNoWayToCloseWhileItRestores = async (
		user: ReturnType<typeof userEvent.setup>,
		dialog: HTMLElement,
		confirmLabel: string,
	) => {
		const confirm = within(dialog).getByRole("button", {
			name: new RegExp(confirmLabel),
		});
		expect(confirm).toBeDisabled();
		expect(within(confirm).getByRole("progressbar")).toBeInTheDocument();
		expect(
			within(dialog).getByRole("button", { name: "Cancel" }),
		).toBeDisabled();

		dialog.focus();
		await user.keyboard("{Escape}");
		await clickOutside(user, dialog);
		expect(dialog).toBeInTheDocument();
	};

	const expectTheChosenBackupWasSentWith = (
		...confirmationsPerRestore: IRestoreConfirmations[]
	) => {
		const restores = mockDatabaseManagementService.restoreBackup.mock.calls;
		expect(
			restores.map(
				([, ...passwordAndConfirmations]) => passwordAndConfirmations,
			),
		).toEqual(
			confirmationsPerRestore.map((confirmations) => [
				chosenPassword,
				confirmations,
			]),
		);
		// Two different files can count as equal, so each one is compared by identity.
		for (const [file] of restores) {
			expect(file).toBe(chosenFile);
		}
	};

	it("asks before it restores a backup that cannot be verified, stays open while it restores, and then shows why that failed", async () => {
		const user = userEvent.setup();
		mockDatabaseManagementService.restoreBackup.mockResolvedValueOnce(
			askAboutTheOldBackup,
		);
		const answerTheConfirmedRestore = answerTheNextRestoreLater();
		renderComponent();

		await restoreTheBackup(user);
		const question = await screen.findByRole("dialog", {
			name: "This backup cannot be verified",
		});
		expect(question).toHaveAccessibleDescription(
			reasonTheBackupCannotBeVerified,
		);
		expect(
			within(question).getByText(
				"Restore it only if you trust where the file comes from.",
			),
		).toBeInTheDocument();

		await user.click(
			within(question).getByRole("button", { name: "Restore anyway" }),
		);
		await expectNoWayToCloseWhileItRestores(user, question, "Restore anyway");
		expectTheChosenBackupWasSentWith({}, { restoreUnverifiableBackup: true });

		answerTheConfirmedRestore(restoreThatStopped(null, "The disk is full."));

		expect(await screen.findByText("The disk is full.")).toBeInTheDocument();
		expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
		expect(
			screen.queryByText(/Restore completed successfully/),
		).not.toBeInTheDocument();
	});

	it("asks before it restores without credentials, stays open while it restores, and then shows the error of a request that failed", async () => {
		const user = userEvent.setup();
		mockDatabaseManagementService.restoreBackup.mockResolvedValueOnce(
			askAboutTheCredentials,
		);
		let failTheConfirmedRestore: (reason: Error) => void = () => {};
		mockDatabaseManagementService.restoreBackup.mockReturnValueOnce(
			new Promise<IDatabaseOperationStatus>((_, reject) => {
				failTheConfirmedRestore = reject;
			}),
		);
		renderComponent();

		await restoreTheBackup(user);
		const question = await screen.findByRole("dialog", {
			name: "Stored credentials in this backup cannot be read",
		});
		expect(question).toHaveAccessibleDescription(reasonNoCredentialCanBeRead);
		expect(
			within(question).getByText(
				"If you restore anyway, Lighthouse removes these credentials so it can start. You must then enter each token again in its Connection.",
			),
		).toBeInTheDocument();

		await user.click(
			within(question).getByRole("button", {
				name: "Restore without credentials",
			}),
		);
		await expectNoWayToCloseWhileItRestores(
			user,
			question,
			"Restore without credentials",
		);
		expectTheChosenBackupWasSentWith({}, { removeUnreadableCredentials: true });

		failTheConfirmedRestore(new Error("The backup could not be restored."));

		expect(
			await screen.findByText("The backup could not be restored."),
		).toBeInTheDocument();
		expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
	});

	it("asks one question after the other, sends both confirmations and reports success", async () => {
		const user = userEvent.setup();
		mockDatabaseManagementService.restoreBackup
			.mockResolvedValueOnce(askAboutTheOldBackup)
			.mockResolvedValueOnce(askAboutTheCredentials)
			.mockResolvedValueOnce(completedRestore);
		renderComponent();

		await restoreTheBackup(user);
		await user.click(
			await screen.findByRole("button", { name: "Restore anyway" }),
		);
		const confirmBoth = await screen.findByRole("button", {
			name: "Restore without credentials",
		});
		expect(screen.getAllByRole("dialog")).toHaveLength(1);
		await user.click(confirmBoth);

		expect(
			await screen.findByText(
				"Restore completed successfully. Your data has been restored.",
			),
		).toBeInTheDocument();
		expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
		expectTheChosenBackupWasSentWith(
			{},
			{ restoreUnverifiableBackup: true },
			{ restoreUnverifiableBackup: true, removeUnreadableCredentials: true },
		);
	});

	it.each([
		{
			way: "Cancel",
			close: (user: ReturnType<typeof userEvent.setup>, dialog: HTMLElement) =>
				user.click(within(dialog).getByRole("button", { name: "Cancel" })),
		},
		{
			way: "Escape",
			close: (user: ReturnType<typeof userEvent.setup>) =>
				user.keyboard("{Escape}"),
		},
		{ way: "a click outside", close: clickOutside },
	])(
		"closes a question with $way, keeps the file and password, and starts over with the first question",
		async ({ close }) => {
			const user = userEvent.setup();
			mockDatabaseManagementService.restoreBackup
				.mockResolvedValueOnce(askAboutTheOldBackup)
				.mockResolvedValueOnce(askAboutTheCredentials)
				.mockResolvedValueOnce(askAboutTheOldBackup);
			renderComponent();
			await restoreTheBackup(user);
			await user.click(
				await screen.findByRole("button", { name: "Restore anyway" }),
			);

			await close(
				user,
				await screen.findByRole("dialog", {
					name: "Stored credentials in this backup cannot be read",
				}),
			);

			await waitFor(() => {
				expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
			});
			expect(screen.getByText("lighthouse-backup.zip")).toBeInTheDocument();
			expect(screen.getByTestId("restore-password")).toHaveValue(
				chosenPassword,
			);

			await user.click(screen.getByTestId("restore-button"));

			await screen.findByRole("dialog", {
				name: "This backup cannot be verified",
			});
			expectTheChosenBackupWasSentWith(
				{},
				{ restoreUnverifiableBackup: true },
				{},
			);
		},
	);

	it("renders clear section", async () => {
		renderComponent();

		await waitFor(() => {
			expect(screen.getByTestId("clear-button")).toBeInTheDocument();
		});
	});

	it("shows blocked alert when operations are blocked", async () => {
		mockDatabaseManagementService.getStatus.mockResolvedValue({
			...defaultStatus,
			isOperationBlocked: true,
			blockedReason: "A background update is currently in progress.",
		});

		renderComponent();

		await waitFor(() => {
			expect(
				screen.getByText(/background update is currently in progress/i),
			).toBeInTheDocument();
		});
	});

	it("shows tooling warning when tooling is not available", async () => {
		mockDatabaseManagementService.getStatus.mockResolvedValue({
			...defaultStatus,
			provider: "postgresql",
			isToolingAvailable: false,
			toolingGuidanceMessage:
				"pg_dump and pg_restore are required on the Lighthouse server.",
			toolingGuidanceUrl: "https://www.postgresql.org/download/",
		});

		renderComponent();

		await waitFor(() => {
			expect(
				screen.getByText(
					/pg_dump and pg_restore are required on the Lighthouse server/i,
				),
			).toBeInTheDocument();
		});
	});

	it("disables backup button when operations are blocked", async () => {
		mockDatabaseManagementService.getStatus.mockResolvedValue({
			...defaultStatus,
			isOperationBlocked: true,
			blockedReason: "Blocked",
		});

		renderComponent();

		await waitFor(() => {
			expect(screen.getByTestId("backup-button")).toBeDisabled();
		});
	});

	it("triggers backup when password is provided and button clicked", async () => {
		const user = userEvent.setup();
		const backupResult: IDatabaseOperationStatus = {
			operationId: "op-1",
			operationType: "Backup",
			state: "Completed",
			failureReason: null,
		};
		mockDatabaseManagementService.createBackup.mockResolvedValue(backupResult);
		mockDatabaseManagementService.downloadBackupArtifact.mockResolvedValue(
			new Blob(["data"]),
		);

		renderComponent();

		await waitFor(() => {
			expect(screen.getByTestId("backup-password")).toBeInTheDocument();
		});

		await user.type(screen.getByTestId("backup-password"), "testPw123");
		await user.click(screen.getByTestId("backup-button"));

		await waitFor(() => {
			expect(mockDatabaseManagementService.createBackup).toHaveBeenCalledWith(
				"testPw123",
			);
		});
	});

	it("shows error when backup fails", async () => {
		const user = userEvent.setup();
		const failedOp: IDatabaseOperationStatus = {
			operationId: "op-1",
			operationType: "Backup",
			state: "Failed",
			failureReason: "Disk full",
		};
		mockDatabaseManagementService.createBackup.mockResolvedValue(failedOp);

		renderComponent();

		await waitFor(() => {
			expect(screen.getByTestId("backup-password")).toBeInTheDocument();
		});

		await user.type(screen.getByTestId("backup-password"), "testPw123");
		await user.click(screen.getByTestId("backup-button"));

		await waitFor(() => {
			expect(screen.getByText(/Disk full/i)).toBeInTheDocument();
		});
	});

	it("shows confirmation dialog before clearing database", async () => {
		const user = userEvent.setup();

		renderComponent();

		await waitFor(() => {
			expect(screen.getByTestId("clear-button")).toBeInTheDocument();
		});

		await user.click(screen.getByTestId("clear-button"));

		await waitFor(() => {
			expect(screen.getByText(/are you sure/i)).toBeInTheDocument();
		});
	});

	it("calls clearDatabase when confirmation is accepted", async () => {
		const user = userEvent.setup();
		const clearResult: IDatabaseOperationStatus = {
			operationId: "op-3",
			operationType: "Clear",
			state: "RestartPending",
			failureReason: null,
		};
		mockDatabaseManagementService.clearDatabase.mockResolvedValue(clearResult);

		renderComponent();

		await waitFor(() => {
			expect(screen.getByTestId("clear-button")).toBeInTheDocument();
		});

		await user.click(screen.getByTestId("clear-button"));

		await waitFor(() => {
			expect(screen.getByTestId("confirm-clear-button")).toBeInTheDocument();
		});

		await user.click(screen.getByTestId("confirm-clear-button"));

		await waitFor(() => {
			expect(mockDatabaseManagementService.clearDatabase).toHaveBeenCalled();
		});
	});

	it("does not call clearDatabase when confirmation is cancelled", async () => {
		const user = userEvent.setup();

		renderComponent();

		await waitFor(() => {
			expect(screen.getByTestId("clear-button")).toBeInTheDocument();
		});

		await user.click(screen.getByTestId("clear-button"));

		await waitFor(() => {
			expect(screen.getByTestId("cancel-clear-button")).toBeInTheDocument();
		});

		await user.click(screen.getByTestId("cancel-clear-button"));

		expect(mockDatabaseManagementService.clearDatabase).not.toHaveBeenCalled();
	});

	it("disables clear button when operations are blocked", async () => {
		mockDatabaseManagementService.getStatus.mockResolvedValue({
			...defaultStatus,
			isOperationBlocked: true,
			blockedReason: "Blocked",
		});

		renderComponent();

		await waitFor(() => {
			expect(screen.getByTestId("clear-button")).toBeDisabled();
		});
	});

	it("disables restore button when operations are blocked", async () => {
		mockDatabaseManagementService.getStatus.mockResolvedValue({
			...defaultStatus,
			isOperationBlocked: true,
			blockedReason: "Blocked",
		});

		renderComponent();

		await waitFor(() => {
			expect(screen.getByTestId("restore-button")).toBeDisabled();
		});
	});

	it("shows active operation status", async () => {
		const activeOp: IDatabaseOperationStatus = {
			operationId: "op-active",
			operationType: "Backup",
			state: "Executing",
			failureReason: null,
		};
		mockDatabaseManagementService.getStatus.mockResolvedValue({
			...defaultStatus,
			isOperationBlocked: true,
			blockedReason: "A database Backup operation is currently active.",
			activeOperation: activeOp,
		});

		renderComponent();

		await waitFor(() => {
			expect(screen.getByText(/Executing/i)).toBeInTheDocument();
		});
	});
});
