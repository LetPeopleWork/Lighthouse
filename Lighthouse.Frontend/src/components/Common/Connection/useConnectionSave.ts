import { useState } from "react";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import type { EnteredConnection } from "../../../models/WorkTracking/EnteredConnection";
import type { IAuthenticationMethod } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { IWorkTrackingSystemOption } from "../../../models/WorkTracking/WorkTrackingSystemOption";
import { ApiError } from "../../../services/Api/ApiError";
import { useTerminology } from "../../../services/TerminologyContext";
import {
	addressChangedElsewhere,
	CONNECTION_COPY,
	type LoadedSignIn,
	savingSignsOut,
	unexplainedRefusalCopy,
} from "./connectionFormRules";
import { useAnswersInTime } from "./useAnswersInTime";

const REFUSED_STATUS = 400;
const CONFLICT_STATUS = 409;

function resolveValidationErrorMessage(
	error: unknown,
	workTrackingSystemTerm: string,
): { message: string; details: string | null } {
	if (error instanceof ApiError && error.code === 403) {
		return {
			message:
				error.message ||
				"You've exceeded the number of additional fields allowed on your plan.",
			details: error.technicalDetails ?? null,
		};
	}

	if (error instanceof ApiError) {
		return { message: error.message, details: error.technicalDetails ?? null };
	}

	return {
		message: unexplainedRefusalCopy(workTrackingSystemTerm),
		details: null,
	};
}

interface ConnectionSaveInputs {
	name: string;
	selectedWorkTrackingSystem: Pick<
		EnteredConnection,
		"id" | "workTrackingSystem"
	> | null;
	selectedAuthMethod: IAuthenticationMethod | null;
	allOptions: IWorkTrackingSystemOption[];
	/** What the form was first filled from; absent while a connection is being created. */
	loaded?: LoadedSignIn;
	validateConnectionSettings: (
		connection: EnteredConnection,
	) => Promise<IConnectionValidationResult>;
	saveConnectionSettings: (connection: EnteredConnection) => Promise<unknown>;
	/** Called once the save is stored, unless the form was left meanwhile. */
	onSaved?: () => void;
}

export const useConnectionSave = ({
	name,
	selectedWorkTrackingSystem,
	selectedAuthMethod,
	allOptions,
	loaded,
	validateConnectionSettings,
	saveConnectionSettings,
	onSaved,
}: ConnectionSaveInputs) => {
	const { getTerm } = useTerminology();
	const workTrackingSystemTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEM);

	const [validationErrorMessage, setValidationErrorMessage] = useState<
		string | null
	>(null);
	const [validationTechnicalDetails, setValidationTechnicalDetails] = useState<
		string | null
	>(null);

	const signInForm = {
		method: selectedAuthMethod,
		options: allOptions,
		loaded,
	};

	const { beforeAsking, disregardEarlierAnswers, isStillOpen } =
		useAnswersInTime();

	const clearValidationFeedback = () => {
		disregardEarlierAnswers();
		setValidationErrorMessage(null);
		setValidationTechnicalDetails(null);
	};

	const showRefusal = (message: string, details: string | null) => {
		setValidationErrorMessage(message);
		setValidationTechnicalDetails(details);
	};

	const showCheckRefusal = (
		message: string,
		details: string | null,
		code: string | undefined,
	) => {
		if (addressChangedElsewhere(signInForm, code)) {
			showRefusal(CONNECTION_COPY.concurrencyConflict, null);
			return;
		}
		showRefusal(message, details);
	};

	const passesTheCheck = async (
		connection: EnteredConnection,
	): Promise<boolean> => {
		const isInTime = beforeAsking();
		try {
			const verdict = await validateConnectionSettings(connection);
			if (!isInTime()) {
				return false;
			}
			if (!verdict.isValid) {
				// The connector knows which field it could not find, which credential was refused,
				// what the work tracking system answered. Saying our own sentence over the top of
				// that leaves the person with nothing to act on.
				showCheckRefusal(
					verdict.message ?? unexplainedRefusalCopy(workTrackingSystemTerm),
					verdict.technicalDetails ?? null,
					verdict.code,
				);
			}
			return verdict.isValid;
		} catch (error) {
			if (!isInTime()) {
				return false;
			}
			const { message, details } = resolveValidationErrorMessage(
				error,
				workTrackingSystemTerm,
			);
			showCheckRefusal(
				message,
				details,
				error instanceof ApiError ? error.problemCode : undefined,
			);
			return false;
		}
	};

	const save = async (connection: EnteredConnection) => {
		try {
			await saveConnectionSettings(connection);
		} catch (error) {
			if (error instanceof ApiError && error.code === CONFLICT_STATUS) {
				showRefusal(CONNECTION_COPY.concurrencyConflict, null);
				return;
			}
			if (error instanceof ApiError && error.code === REFUSED_STATUS) {
				showRefusal(error.message, error.technicalDetails ?? null);
				return;
			}
			throw error;
		}
		// What is stored has a new version, so a form that stayed open would be refused at its next save.
		if (isStillOpen()) {
			onSaved?.();
		}
	};

	const handleSave = async () => {
		if (!selectedWorkTrackingSystem || !selectedAuthMethod) {
			return;
		}

		clearValidationFeedback();

		const connection: EnteredConnection = {
			id: selectedWorkTrackingSystem.id,
			name,
			workTrackingSystem: selectedWorkTrackingSystem.workTrackingSystem,
			options: allOptions,
			authenticationMethodKey: selectedAuthMethod.key,
			concurrencyToken: loaded?.concurrencyToken,
		};

		if (savingSignsOut(signInForm) || (await passesTheCheck(connection))) {
			await save(connection);
		}
	};

	return {
		validationErrorMessage,
		validationTechnicalDetails,
		clearValidationFeedback,
		handleSave,
	};
};
