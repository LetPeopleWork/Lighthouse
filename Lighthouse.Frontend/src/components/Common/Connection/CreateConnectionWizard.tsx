import {
	Alert,
	Box,
	Button,
	Link,
	Step,
	StepLabel,
	Stepper,
	TextField,
	Typography,
} from "@mui/material";
import type React from "react";
import { useContext, useMemo, useState } from "react";
import { Link as RouterLink } from "react-router";
import { useBaseUrl } from "../../../hooks/useBaseUrl";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useOAuthPopup } from "../../../hooks/useOAuthPopup";
import type { IProposedLevel } from "../../../models/Mapping/ProposedLevel";
import { settingsTabPath } from "../../../models/Settings/settingsAreas";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import type {
	EnteredConnection,
	SavedConnection,
} from "../../../models/WorkTracking/EnteredConnection";
import type {
	TrackersState,
	TrackerTemplate,
} from "../../../models/WorkTracking/TrackerTemplate";
import type { IAuthenticationMethod } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { IWorkTrackingSystemOption } from "../../../models/WorkTracking/WorkTrackingSystemOption";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import ActionButton from "../ActionButton/ActionButton";
import AuthMethodDropdown from "../Connections/AuthMethodDropdown";
import CouldNotLoad from "../CouldNotLoad/CouldNotLoad";
import LoadingAnimation from "../LoadingAnimation/LoadingAnimation";
import AllowedFolderFields from "./AllowedFolderFields";
import { isFolderField } from "./allowedFolderPath";
import {
	CONNECTION_COPY,
	type ConnectionStage,
	emptyOptionsOf,
	fieldsOfNewConnection,
	hasItemTypesStage,
	isFilledIn,
	isOAuthMethod,
	nameOfField,
	oauthCallbackUrl,
	placeholderOf,
	signInWordsOf,
	stagesFor,
	withValue,
} from "./connectionFormRules";
import ItemTypesPerLevelStep from "./ItemTypesPerLevelStep";
import SecretHandlingNotice, {
	containsSecretField,
} from "./SecretHandlingNotice";
import { useAnswersInTime } from "./useAnswersInTime";

const POPUP_BLOCKED_COPY =
	"Your browser blocked the OAuth popup. Allow popups for this site and click Connect/Reconnect again.";

const CANCELLED_COPY = "OAuth was cancelled. Click Connect to try again.";

/** Said only when the refusal arrived without a word of its own to say. */
const UNEXPLAINED_REFUSAL_COPY =
	"Could not validate the connection. Check your settings and try again.";

const UNEXPLAINED_SAVE_FAILURE_COPY =
	"Could not save the connection. Check your settings and try again.";

interface InlineMessage {
	severity: "error" | "info";
	text: string;
}

const STAGE_LABELS: Record<ConnectionStage, string> = {
	choose: "Choose Type",
	configuration: "Configuration",
	itemTypes: "Item types per level",
	name: "Name & Create",
};

interface CreateConnectionWizardProps {
	trackers: TrackersState;
	validateConnection: (
		connection: EnteredConnection,
	) => Promise<IConnectionValidationResult>;
	saveConnection: (connection: EnteredConnection) => Promise<SavedConnection>;
	/** A draft stored for a sign-in was given up again, so a list of connections read meanwhile is old. */
	onDraftDeleted: () => void;
	onCancel: () => void;
	onComplete?: () => void;
}

const CreateConnectionWizard: React.FC<CreateConnectionWizardProps> = ({
	trackers,
	validateConnection,
	saveConnection,
	onDraftDeleted,
	onCancel,
	onComplete,
}) => {
	const [activeStep, setActiveStep] = useState(0);
	const [selectedSystem, setSelectedSystem] = useState<TrackerTemplate | null>(
		null,
	);
	const [selectedAuthMethod, setSelectedAuthMethod] =
		useState<IAuthenticationMethod | null>(null);
	const [authOptions, setAuthOptions] = useState<IWorkTrackingSystemOption[]>(
		[],
	);
	const [requiredOtherOptions, setRequiredOtherOptions] = useState<
		IWorkTrackingSystemOption[]
	>([]);
	const [optionalOtherOptions, setOptionalOtherOptions] = useState<
		IWorkTrackingSystemOption[]
	>([]);
	const [connectionName, setConnectionName] = useState("");
	const [validating, setValidating] = useState(false);
	/** Lasts until the sign-in window is closed: a second window would take the end of the first one for its own. */
	const [signingIn, setSigningIn] = useState(false);
	const [validationError, setValidationError] = useState<string | null>(null);
	const [validationTechnicalDetails, setValidationTechnicalDetails] = useState<
		string | null
	>(null);
	/** While a connection is stored or deleted, nothing may be pressed that changes which one the next save is about. */
	const [storing, setStoring] = useState(false);
	/** The connection as it was last stored, so that the next save changes that one from its newest version. */
	const [draft, setDraft] = useState<SavedConnection | null>(null);
	const { beforeAsking, disregardEarlierAnswers } = useAnswersInTime();
	const [inlineMessage, setInlineMessage] = useState<InlineMessage | null>(
		null,
	);
	const [chosenTypes, setChosenTypes] = useState<IProposedLevel[] | null>(null);
	const [itemTypesReady, setItemTypesReady] = useState(false);
	const { connectionsApi, connectionMappingService } =
		useContext(ApiServiceContext);
	const { openOAuthPopup } = useOAuthPopup();

	const { licenseStatus } = useLicenseRestrictions();
	const canUsePremiumFeatures = licenseStatus?.canUsePremiumFeatures ?? true;
	const baseUrl = useBaseUrl();
	const callbackUrl = oauthCallbackUrl(baseUrl, globalThis.location.origin);
	const isOAuthSelected = isOAuthMethod(selectedAuthMethod);
	const hasBaseUrl = Boolean(baseUrl && baseUrl.length > 0);

	const tracker = selectedSystem?.workTrackingSystem;
	const hasItemTypesStep = hasItemTypesStage(tracker);
	const stages = stagesFor(tracker);
	const stage = stages[activeStep];
	const goToNextStep = () => setActiveStep((previous) => previous + 1);

	const giveUpWaiting = () => {
		disregardEarlierAnswers();
		setValidating(false);
	};

	const clearValidationFeedback = () => {
		setValidationError(null);
		setValidationTechnicalDetails(null);
	};

	const selectSystem = async (system: TrackerTemplate) => {
		giveUpWaiting();
		setSelectedSystem(system);
		setChosenTypes(null);
		setItemTypesReady(false);
		setConnectionName(system.name);
		clearValidationFeedback();

		const { method, authOptions, otherOptions } = fieldsOfNewConnection(system);
		setSelectedAuthMethod(method);
		setAuthOptions(authOptions);
		setRequiredOtherOptions(otherOptions.filter((opt) => !opt.isOptional));
		setOptionalOtherOptions(otherOptions.filter((opt) => opt.isOptional));

		setActiveStep(1);

		// A stored connection cannot become one of another tracker, so the next sign-in needs a new draft.
		if (
			draft !== null &&
			system.workTrackingSystem !== selectedSystem?.workTrackingSystem
		) {
			await discardDraft(draft);
		}
	};

	const handleAuthMethodChange = (key: string) => {
		giveUpWaiting();
		const availableMethods =
			selectedSystem?.availableAuthenticationMethods ?? [];
		const method = availableMethods.find((m) => m.key === key);
		if (method) {
			setSelectedAuthMethod(method);
			setAuthOptions(emptyOptionsOf(method));
		}
	};

	const handleAuthOptionChange = (key: string, value: string) => {
		giveUpWaiting();
		setAuthOptions((prev) => withValue(prev, key, value));
	};

	const handleRequiredOtherOptionChange = (key: string, value: string) => {
		giveUpWaiting();
		setRequiredOtherOptions((prev) => withValue(prev, key, value));
	};

	const allOptions = useMemo(
		() => [...authOptions, ...requiredOtherOptions, ...optionalOtherOptions],
		[authOptions, requiredOtherOptions, optionalOtherOptions],
	);

	const configInputsValid = isFilledIn([
		...authOptions,
		...requiredOtherOptions,
	]);

	const whatWasEntered = (): EnteredConnection | null =>
		selectedSystem &&
		selectedAuthMethod && {
			id: draft?.id ?? null,
			concurrencyToken: draft?.concurrencyToken,
			name: connectionName,
			workTrackingSystem: selectedSystem.workTrackingSystem,
			authenticationMethodKey: selectedAuthMethod.key,
			options: allOptions,
		};

	const saveAndKeepVersion = async (
		entered: EnteredConnection,
	): Promise<SavedConnection> => {
		const saved = await saveConnection(entered);
		setDraft(saved);
		return saved;
	};

	// The connection exists by now; a refusal leaves it with its create defaults, to be edited on Connection mapping.
	const storeChosenTypes = async (connectionId: number | null) => {
		if (!hasItemTypesStep || chosenTypes === null || connectionId === null) {
			return;
		}
		await connectionMappingService.setStartingTypes(connectionId, chosenTypes);
	};

	const handleCreate = async () => {
		const entered = whatWasEntered();
		if (!entered) return;
		const isInTime = beforeAsking();
		setStoring(true);
		clearValidationFeedback();
		try {
			const saved = await saveAndKeepVersion(entered);
			await storeChosenTypes(saved.id);
			if (isInTime()) {
				onComplete?.();
			}
		} catch (error) {
			if (error instanceof ApiError && error.code !== 403) {
				setValidationError(`Could not save the connection: ${error.message}`);
				setValidationTechnicalDetails(error.technicalDetails ?? null);
			} else {
				setValidationError(UNEXPLAINED_SAVE_FAILURE_COPY);
			}
		} finally {
			setStoring(false);
		}
	};

	const deleteDraft = async ({ id }: SavedConnection): Promise<void> => {
		if (id !== null) {
			// A draft that cannot be deleted is left behind and can be deleted from the list.
			await connectionsApi.deleteConnection(id).catch(() => undefined);
		}
		onDraftDeleted();
	};

	const discardDraft = async (discarded: SavedConnection): Promise<void> => {
		// Forgotten first, so that a slow deletion cannot hand the draft to the next sign-in.
		setDraft(null);
		await deleteDraft(discarded);
	};

	const startOAuthHandshake = async () => {
		clearValidationFeedback();
		setInlineMessage(null);
		setSigningIn(true);
		const isInTime = beforeAsking();
		try {
			const entered = whatWasEntered();
			if (entered === null) {
				setValidationError(
					"Cannot start OAuth connect: missing system or auth method.",
				);
				return;
			}
			// Also a draft that is stored already: another address stored after the sign-in would drop it.
			setStoring(true);
			const saved = await saveAndKeepVersion(entered).finally(() =>
				setStoring(false),
			);
			if (saved.id === null) {
				setValidationError(
					"Could not save the connection before starting OAuth connect.",
				);
				return;
			}
			if (!isInTime()) {
				await discardDraft(saved);
				return;
			}
			const authorizationUrl = await connectionsApi.startSignIn(saved.id);
			if (!isInTime()) {
				return;
			}
			const result = await openOAuthPopup(authorizationUrl);
			if (!isInTime()) {
				return;
			}
			switch (result.status) {
				case "success":
					goToNextStep();
					return;
				case "popup_blocked":
					setInlineMessage({ severity: "error", text: POPUP_BLOCKED_COPY });
					await discardDraft(saved);
					return;
				case "cancelled":
					setInlineMessage({ severity: "info", text: CANCELLED_COPY });
					await discardDraft(saved);
					return;
				case "error":
					setInlineMessage({
						severity: "error",
						text: result.reason ?? "OAuth failed.",
					});
					await discardDraft(saved);
					return;
			}
		} catch (error) {
			if (!isInTime()) {
				return;
			}
			const message =
				error instanceof ApiError
					? error.message
					: "Failed to start the OAuth connect flow.";
			setValidationError(message);
			setValidationTechnicalDetails(
				error instanceof ApiError ? (error.technicalDetails ?? null) : null,
			);
		} finally {
			setSigningIn(false);
		}
	};

	const handleNext = async () => {
		if (stage === "itemTypes") {
			goToNextStep();
			return;
		}

		if (stage !== "configuration") {
			return;
		}

		if (isOAuthSelected) {
			await startOAuthHandshake();
			return;
		}

		const entered = whatWasEntered();
		if (!entered) return;
		setValidating(true);
		clearValidationFeedback();
		const isInTime = beforeAsking();
		try {
			const validation = await validateConnection(entered);
			if (!isInTime()) {
				return;
			}
			if (validation.isValid) {
				goToNextStep();
			} else {
				// A refusal that came as a verdict explains itself just as a thrown one does; the
				// branch below already shows that explanation, and this one used to talk over it.
				setValidationError(validation.message ?? UNEXPLAINED_REFUSAL_COPY);
				setValidationTechnicalDetails(validation.technicalDetails ?? null);
			}
		} catch (error) {
			if (!isInTime()) {
				return;
			}
			if (error instanceof ApiError && error.code !== 403) {
				setValidationError(error.message);
				setValidationTechnicalDetails(error.technicalDetails ?? null);
			} else {
				setValidationError(UNEXPLAINED_REFUSAL_COPY);
			}
		} finally {
			if (isInTime()) {
				setValidating(false);
			}
		}
	};

	const handleCancel = async () => {
		giveUpWaiting();
		if (draft !== null) {
			setStoring(true);
			await deleteDraft(draft).finally(() => setStoring(false));
		}
		onCancel();
	};

	const handleBack = () => {
		giveUpWaiting();
		clearValidationFeedback();
		setActiveStep((prev) => prev - 1);
	};

	const showAuthMethodSelector =
		(selectedSystem?.availableAuthenticationMethods?.length ?? 0) > 1;

	const renderErrorAlert = () =>
		validationError ? (
			<Alert severity="error" sx={{ width: "100%" }}>
				<Typography variant="body2">{validationError}</Typography>
				{validationTechnicalDetails && (
					<Typography variant="caption" sx={{ display: "block", mt: 1 }}>
						{validationTechnicalDetails}
					</Typography>
				)}
			</Alert>
		) : null;

	const renderStep1 = () => (
		<Box sx={{ display: "flex", flexDirection: "column", gap: 2, mt: 2 }}>
			<Typography variant="body1">
				Select the type of work tracking system to connect:
			</Typography>
			{trackers.status === "ready" &&
				trackers.trackers.map((system) => (
					<Button
						key={system.workTrackingSystem}
						variant="outlined"
						onClick={() => selectSystem(system)}
						disabled={storing}
						sx={{ justifyContent: "flex-start", textTransform: "none" }}
					>
						{system.name}
					</Button>
				))}
		</Box>
	);

	const renderStep2 = () => {
		const showOAuthFields = isOAuthSelected && canUsePremiumFeatures;
		const showOAuthUpgrade = isOAuthSelected && !canUsePremiumFeatures;
		const showSchemaAuthFields = !isOAuthSelected || showOAuthFields;
		const showSecretHandlingNotice = containsSecretField(
			showSchemaAuthFields
				? [...authOptions, ...requiredOtherOptions]
				: requiredOtherOptions,
		);

		return (
			<Box sx={{ display: "flex", flexDirection: "column", gap: 2, mt: 2 }}>
				{showAuthMethodSelector && (
					<AuthMethodDropdown
						methods={selectedSystem?.availableAuthenticationMethods ?? []}
						selectedKey={selectedAuthMethod?.key ?? ""}
						canUsePremiumFeatures={canUsePremiumFeatures}
						label={signInWordsOf(tracker).choice}
						onChange={handleAuthMethodChange}
					/>
				)}

				{showOAuthFields && !hasBaseUrl && (
					<Alert severity="warning">
						Your callback URL may be incorrect. Set Lighthouse:BaseUrl in your
						server configuration to guarantee OAuth registration works.
					</Alert>
				)}

				{showOAuthUpgrade && (
					<Alert
						severity="info"
						data-testid="oauth-premium-upgrade-affordance-wizard"
					>
						<Typography variant="body2">
							OAuth 2.0 authentication is a Premium feature. Upgrade to Premium
							to connect via OAuth.{" "}
							<Link
								component={RouterLink}
								to={settingsTabPath("system", "license")}
							>
								View license options
							</Link>
						</Typography>
					</Alert>
				)}

				{showSecretHandlingNotice && <SecretHandlingNotice />}

				{showSchemaAuthFields &&
					authOptions.map((option) =>
						isFolderField(option.key) ? (
							<AllowedFolderFields
								key={option.key}
								path={option.value}
								onPathChange={(path) =>
									handleAuthOptionChange(option.key, path)
								}
							/>
						) : (
							<TextField
								key={option.key}
								label={nameOfField(selectedAuthMethod, option.key)}
								placeholder={placeholderOf(option.key)}
								type={option.isSecret ? "password" : "text"}
								fullWidth
								value={option.value}
								onChange={(e) =>
									handleAuthOptionChange(option.key, e.target.value)
								}
							/>
						),
					)}

				{showOAuthFields && (
					<TextField
						label="Callback URL"
						value={callbackUrl}
						slotProps={{ input: { readOnly: true } }}
						fullWidth
					/>
				)}

				{requiredOtherOptions.map((option) => (
					<TextField
						key={option.key}
						label={option.key}
						type={option.isSecret ? "password" : "text"}
						fullWidth
						value={option.value}
						onChange={(e) =>
							handleRequiredOtherOptionChange(option.key, e.target.value)
						}
					/>
				))}

				{renderErrorAlert()}

				{inlineMessage !== null && (
					<Alert
						severity={inlineMessage.severity}
						sx={{ width: "100%" }}
						data-testid="create-wizard-oauth-inline-message"
					>
						{inlineMessage.text}
					</Alert>
				)}
			</Box>
		);
	};

	const renderStep3 = () => (
		<Box sx={{ display: "flex", flexDirection: "column", gap: 2, mt: 2 }}>
			{renderErrorAlert()}
			<TextField
				label="Connection Name"
				fullWidth
				value={connectionName}
				onChange={(e) => setConnectionName(e.target.value)}
			/>
		</Box>
	);

	const renderItemTypesStep = () =>
		selectedSystem ? (
			<ItemTypesPerLevelStep
				tracker={selectedSystem.workTrackingSystem}
				trackerName={selectedSystem.name}
				chosen={chosenTypes}
				onChosenChange={setChosenTypes}
				onReadyChange={setItemTypesReady}
			/>
		) : null;

	const renderStepContent = () => {
		switch (stage) {
			case "choose":
				return renderStep1();
			case "configuration":
				return renderStep2();
			case "itemTypes":
				return renderItemTypesStep();
			case "name":
				return renderStep3();
			default:
				return null;
		}
	};

	const isAsking = validating || signingIn;
	const isNextDisabled = () => {
		if (storing) return true;
		if (stage === "configuration") return !configInputsValid || isAsking;
		if (stage === "itemTypes") return !itemTypesReady;
		return false;
	};

	if (trackers.status === "failed") {
		return (
			<CouldNotLoad
				message={CONNECTION_COPY.formNotLoaded}
				buttonText="Retry"
				onTryAgain={trackers.askAgain}
			/>
		);
	}

	return (
		<LoadingAnimation
			isLoading={trackers.status === "loading"}
			hasError={false}
		>
			<Box sx={{ width: "100%", p: 3 }}>
				<Stepper activeStep={activeStep} alternativeLabel>
					{stages.map((each) => (
						<Step key={each}>
							<StepLabel>{STAGE_LABELS[each]}</StepLabel>
						</Step>
					))}
				</Stepper>

				{renderStepContent()}

				<Box
					sx={{
						display: "flex",
						justifyContent: "flex-end",
						gap: 1,
						mt: 3,
					}}
				>
					<Button variant="outlined" onClick={handleCancel} disabled={storing}>
						Cancel
					</Button>

					{activeStep > 0 && (
						<Button variant="outlined" onClick={handleBack} disabled={storing}>
							Back
						</Button>
					)}

					{(stage === "configuration" || stage === "itemTypes") && (
						<Button
							variant="contained"
							onClick={handleNext}
							disabled={isNextDisabled()}
						>
							{isAsking && stage === "configuration" ? "Validating..." : "Next"}
						</Button>
					)}

					{stage === "name" && (
						<ActionButton
							buttonText="Create"
							onClickHandler={handleCreate}
							buttonVariant="contained"
							disabled={connectionName === "" || storing}
						/>
					)}
				</Box>
			</Box>
		</LoadingAnimation>
	);
};

export default CreateConnectionWizard;
