import { describe, expect, it } from "vitest";
import type { IDatabaseOperationStatus } from "../../../models/DatabaseManagement/DatabaseManagementTypes";
import { questionAskedBy } from "./restoreQuestion";

const reasonTheRestoreStopped = "Why the restore stopped.";

const restoreThatStopped = (
	failureCode: IDatabaseOperationStatus["failureCode"],
	failureReason: string | null = reasonTheRestoreStopped,
): IDatabaseOperationStatus => ({
	operationId: "op-restore",
	operationType: "Restore",
	state: "Failed",
	failureReason,
	failureCode,
});

describe("questionAskedBy", () => {
	it("asks whether to restore a backup that cannot be verified", () => {
		expect(
			questionAskedBy(restoreThatStopped("BackupNotVerifiable"), {}),
		).toEqual({
			title: "This backup cannot be verified",
			reason: reasonTheRestoreStopped,
			consequence: "Restore it only if you trust where the file comes from.",
			confirmLabel: "Restore anyway",
			confirmationsOnceConfirmed: { restoreUnverifiableBackup: true },
		});
	});

	it("asks whether to restore without the credentials that cannot be read", () => {
		expect(
			questionAskedBy(restoreThatStopped("CredentialsUnreadable"), {}),
		).toEqual({
			title: "Stored credentials in this backup cannot be read",
			reason: reasonTheRestoreStopped,
			consequence:
				"If you restore anyway, Lighthouse removes these credentials so it can start. You must then enter each token again in its Connection.",
			confirmLabel: "Restore without credentials",
			confirmationsOnceConfirmed: { removeUnreadableCredentials: true },
		});
	});

	it("keeps the confirmation already given when the second question is confirmed", () => {
		const question = questionAskedBy(
			restoreThatStopped("CredentialsUnreadable"),
			{ restoreUnverifiableBackup: true },
		);

		expect(question?.confirmationsOnceConfirmed).toEqual({
			restoreUnverifiableBackup: true,
			removeUnreadableCredentials: true,
		});
	});

	it.each(["WrongPassword", "BackupChanged", null, undefined] as const)(
		"asks nothing when the restore failed with the code %s",
		(failureCode) => {
			expect(questionAskedBy(restoreThatStopped(failureCode), {})).toBeNull();
		},
	);

	it("invents no reason when the answer gives none", () => {
		const question = questionAskedBy(
			restoreThatStopped("BackupNotVerifiable", null),
			{},
		);

		expect(question?.reason).toBe("");
	});
});
