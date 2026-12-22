import { useState } from "react";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import type {
	IAuthenticationMethod,
	IWorkTrackingSystemConnection,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { IWorkTrackingSystemOption } from "../../../models/WorkTracking/WorkTrackingSystemOption";
import type { IWriteBackMappingDefinition } from "../../../models/WorkTracking/WriteBackMappingDefinition";
import { ApiError } from "../../../services/Api/ApiError";
import { useTerminology } from "../../../services/TerminologyContext";
import { CONNECTION_COPY, unexplainedRefusalCopy } from "./connectionFormRules";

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
	writeBackMappings: IWriteBackMappingDefinition[];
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
	writeBackMappings,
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

	const handleSave = async () => {
		if (selectedWorkTrackingSystem && selectedAuthMethod) {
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
				writeBackMappingDefinitions: writeBackMappings,
			};

			try {
				const verdict = await validateConnectionSettings(connection);
				if (!verdict.isValid) {
					// The connector knows which field it could not find, which credential was refused,
					// what the work tracking system answered. Saying our own sentence over the top of
					// that leaves the person with nothing to act on.
					setValidationErrorMessage(
						verdict.message ?? unexplainedRefusalCopy(workTrackingSystemTerm),
					);
					setValidationTechnicalDetails(verdict.technicalDetails ?? null);
					return;
				}
			} catch (error) {
				const { message, details } = resolveValidationErrorMessage(
					error,
					workTrackingSystemTerm,
				);
				setValidationErrorMessage(message);
				setValidationTechnicalDetails(details);
				return;
			}

			await save(connection);
		}
	};

	const save = async (connection: IWorkTrackingSystemConnection) => {
		try {
			await saveConnectionSettings(connection);
		} catch (error_) {
			if (error_ instanceof ApiError && error_.code === CONFLICT_STATUS) {
				setValidationErrorMessage(CONNECTION_COPY.concurrencyConflict);
				setValidationTechnicalDetails(null);
				return;
			}
			throw error_;
		}
	};

	return {
		validationErrorMessage,
		validationTechnicalDetails,
		clearValidationFeedback,
		handleSave,
	};
};
