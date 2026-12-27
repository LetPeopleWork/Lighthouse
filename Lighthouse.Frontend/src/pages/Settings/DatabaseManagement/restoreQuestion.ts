import type {
	IDatabaseOperationStatus,
	IRestoreConfirmations,
} from "../../../models/DatabaseManagement/DatabaseManagementTypes";

type QuestionCode = "BackupNotVerifiable" | "CredentialsUnreadable";

interface QuestionCopy {
	readonly title: string;
	readonly consequence: string;
	readonly confirmLabel: string;
	readonly confirmation: IRestoreConfirmations;
}

export interface RestoreQuestion {
	readonly title: string;
	readonly reason: string;
	readonly consequence: string;
	readonly confirmLabel: string;
	readonly confirmationsOnceConfirmed: IRestoreConfirmations;
}

const questions: Readonly<Record<QuestionCode, QuestionCopy>> = {
	BackupNotVerifiable: {
		title: "This backup cannot be verified",
		consequence: "Restore it only if you trust where the file comes from.",
		confirmLabel: "Restore anyway",
		confirmation: { restoreUnverifiableBackup: true },
	},
	CredentialsUnreadable: {
		title: "Stored credentials in this backup cannot be read",
		consequence:
			"If you restore anyway, Lighthouse removes these credentials so it can start. You must then enter each token again in its Connection.",
		confirmLabel: "Restore without credentials",
		confirmation: { removeUnreadableCredentials: true },
	},
};

const asksAQuestion = (
	code: IDatabaseOperationStatus["failureCode"],
): code is QuestionCode =>
	code === "BackupNotVerifiable" || code === "CredentialsUnreadable";

export const questionAskedBy = (
	status: IDatabaseOperationStatus,
	confirmationsSoFar: IRestoreConfirmations,
): RestoreQuestion | null => {
	if (!asksAQuestion(status.failureCode)) {
		return null;
	}

	const { confirmation, ...copy } = questions[status.failureCode];

	return {
		...copy,
		reason: status.failureReason ?? "",
		confirmationsOnceConfirmed: { ...confirmationsSoFar, ...confirmation },
	};
};
