import { useState } from "react";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import type {
	IAuthenticationMethod,
	IWorkTrackingSystemConnection,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { IWorkTrackingSystemOption } from "../../../models/WorkTracking/WorkTrackingSystemOption";
import { ApiError } from "../../../services/Api/ApiError";
import { useTerminology } from "../../../services/TerminologyContext";
import { CONNECTION_COPY, unexplainedRefusalCopy } from "./connectionFormRules";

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
	selectedWorkTrackingSystem: IWorkTrackingSystemConnection | null;
	selectedAuthMethod: IAuthenticationMethod | null;
	allOptions: IWorkTrackingSystemOption[];
	additionalFields: IAdditionalFieldDefinition[];
	/** The version the form was filled from, so that a change by someone else since then is a conflict. */
	concurrencyToken?: string;
	/** Whether the save drops the sign-in that a check before it would need. */
	signsOut?: boolean;
	validateConnectionSettings: (
		connection: IWorkTrackingSystemConnection,
	) => Promise<IConnectionValidationResult>;
	saveConnectionSettings: (
		connection: IWorkTrackingSystemConnection,
	) => Promise<unknown>;
}

export const useConnectionSave = ({
	name,
	selectedWorkTrackingSystem,
	selectedAuthMethod,
	allOptions,
	additionalFields,
	concurrencyToken,
	signsOut = false,
	validateConnectionSettings,
	saveConnectionSettings,
}: ConnectionSaveInputs) => {
	const { getTerm } = useTerminology();
	const workTrackingSystemTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEM);

	const [validationErrorMessage, setValidationErrorMessage] = useState<
		string | null
	>(null);
	const [validationTechnicalDetails, setValidationTechnicalDetails] = useState<
		string | null
	>(null);

	const clearValidationFeedback = () => {
		setValidationErrorMessage(null);
		setValidationTechnicalDetails(null);
	};

	const showRefusal = (message: string, details: string | null) => {
		setValidationErrorMessage(message);
		setValidationTechnicalDetails(details);
	};

	const passesTheCheck = async (
		connection: IWorkTrackingSystemConnection,
	): Promise<boolean> => {
		try {
			const verdict = await validateConnectionSettings(connection);
			if (!verdict.isValid) {
				// The connector knows which field it could not find, which credential was refused,
				// what the work tracking system answered. Saying our own sentence over the top of
				// that leaves the person with nothing to act on.
				showRefusal(
					verdict.message ?? unexplainedRefusalCopy(workTrackingSystemTerm),
					verdict.technicalDetails ?? null,
				);
			}
			return verdict.isValid;
		} catch (error) {
			const { message, details } = resolveValidationErrorMessage(
				error,
				workTrackingSystemTerm,
			);
			showRefusal(message, details);
			return false;
		}
	};

	const save = async (connection: IWorkTrackingSystemConnection) => {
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
	};

	const handleSave = async () => {
		if (!selectedWorkTrackingSystem || !selectedAuthMethod) {
			return;
		}

		clearValidationFeedback();

		const connection: IWorkTrackingSystemConnection = {
			id: selectedWorkTrackingSystem.id,
			name,
			workTrackingSystem: selectedWorkTrackingSystem.workTrackingSystem,
			options: allOptions,
			authenticationMethodKey: selectedAuthMethod.key,
			workTrackingSystemGetDataRetrievalDisplayName:
				selectedWorkTrackingSystem.workTrackingSystemGetDataRetrievalDisplayName,
			additionalFieldDefinitions: additionalFields,
			concurrencyToken,
		};

		if (signsOut || (await passesTheCheck(connection))) {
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
