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
import { useCallback, useContext, useEffect, useMemo, useState } from "react";
import { Link as RouterLink } from "react-router";
import { useBaseUrl } from "../../../hooks/useBaseUrl";
import { useForgetConfiguredConnections } from "../../../hooks/useConfiguredConnections";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useOAuthPopup } from "../../../hooks/useOAuthPopup";
import type { IProposedLevel } from "../../../models/Mapping/ProposedLevel";
import { settingsTabPath } from "../../../models/Settings/settingsAreas";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import type {
	IAuthenticationMethod,
	IWorkTrackingSystemConnection,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { IWorkTrackingSystemOption } from "../../../models/WorkTracking/WorkTrackingSystemOption";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import ActionButton from "../ActionButton/ActionButton";
import AuthMethodDropdown from "../Connections/AuthMethodDropdown";
import LoadingAnimation from "../LoadingAnimation/LoadingAnimation";
import { isOAuthMethod, nameOfField } from "./connectionFormRules";
import ItemTypesPerLevelStep from "./ItemTypesPerLevelStep";
import SecretHandlingNotice, {
	containsSecretField,
} from "./SecretHandlingNotice";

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

const buildOAuthCallbackUrl = (baseUrl: string | null): string => {
	const root =
		baseUrl && baseUrl.length > 0 ? baseUrl : globalThis.location.origin;
	return `${root}/api/oauth/callback`;
};

type Stage = "choose" | "configuration" | "itemTypes" | "name";

const STAGE_LABELS: Record<Stage, string> = {
	choose: "Choose Type",
	configuration: "Configuration",
	itemTypes: "Item types per level",
	name: "Name & Create",
};

/** These trackers read no item types the admin could choose, so the step is not shown for them. */
const TRACKERS_WITHOUT_ITEM_TYPES = new Set(["Linear", "Csv"]);

interface CreateConnectionWizardProps {
	getSupportedSystems: () => Promise<IWorkTrackingSystemConnection[]>;
	validateConnection: (
		connection: IWorkTrackingSystemConnection,
	) => Promise<IConnectionValidationResult>;
	saveConnection: (
		connection: IWorkTrackingSystemConnection,
	) => Promise<IWorkTrackingSystemConnection>;
	onCancel: () => void;
	onComplete?: () => void;
}

const CreateConnectionWizard: React.FC<CreateConnectionWizardProps> = ({
	getSupportedSystems,
	validateConnection,
	saveConnection,
	onCancel,
	onComplete,
}) => {
	const [activeStep, setActiveStep] = useState(0);
	const [loading, setLoading] = useState(true);
	const [supportedSystems, setSupportedSystems] = useState<
		IWorkTrackingSystemConnection[]
	>([]);
	const [selectedSystem, setSelectedSystem] =
		useState<IWorkTrackingSystemConnection | null>(null);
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
	const [validationError, setValidationError] = useState<string | null>(null);
	const [validationTechnicalDetails, setValidationTechnicalDetails] = useState<
		string | null
	>(null);
	const [saving, setSaving] = useState(false);
	const [draftConnectionId, setDraftConnectionId] = useState<number | null>(
		null,
	);
	const forgetConfiguredConnections = useForgetConfiguredConnections();
	const [inlineMessage, setInlineMessage] = useState<InlineMessage | null>(
		null,
	);
	const [chosenTypes, setChosenTypes] = useState<IProposedLevel[] | null>(null);
	const [itemTypesReady, setItemTypesReady] = useState(false);
	const { oauthService, workTrackingSystemService, connectionMappingService } =
		useContext(ApiServiceContext);
	const { openOAuthPopup } = useOAuthPopup();

	const { licenseStatus } = useLicenseRestrictions();
	const canUsePremiumFeatures = licenseStatus?.canUsePremiumFeatures ?? true;
	const baseUrl = useBaseUrl();
	const callbackUrl = buildOAuthCallbackUrl(baseUrl);
	const isOAuthSelected = isOAuthMethod(selectedAuthMethod);
	const hasBaseUrl = Boolean(baseUrl && baseUrl.length > 0);

	const hasItemTypesStep =
		selectedSystem !== null &&
		!TRACKERS_WITHOUT_ITEM_TYPES.has(selectedSystem.workTrackingSystem);
	const stages: Stage[] = hasItemTypesStep
		? ["choose", "configuration", "itemTypes", "name"]
		: ["choose", "configuration", "name"];
	const stage = stages[activeStep];
	const goToNextStep = () => setActiveStep((previous) => previous + 1);

	const getAllAuthOptionKeys = useCallback(
		(connection: IWorkTrackingSystemConnection | null): Set<string> => {
			if (!connection) return new Set();
			const allKeys = new Set<string>();
			for (const method of connection.availableAuthenticationMethods ?? []) {
				for (const option of method.options) {
					allKeys.add(option.key);
				}
			}
			return allKeys;
		},
		[],
	);

	// biome-ignore lint/correctness/useExhaustiveDependencies: supported systems are fetched once on mount; refetching on dep changes would re-run while the user is mid-flow.
	useEffect(() => {
		const fetchSystems = async () => {
			setLoading(true);
			try {
				const systems = await getSupportedSystems();
				setSupportedSystems(systems);
			} finally {
				setLoading(false);
			}
		};
		fetchSystems().catch((error) => {
			console.error("Error fetching supported systems:", error);
		});
	}, []);

	const clearValidationFeedback = () => {
		setValidationError(null);
		setValidationTechnicalDetails(null);
	};

	const selectSystem = async (system: IWorkTrackingSystemConnection) => {
		setSelectedSystem(system);
		setChosenTypes(null);
		setItemTypesReady(false);
		setConnectionName(system.name);
		clearValidationFeedback();

		const availableMethods = system.availableAuthenticationMethods ?? [];
		const defaultMethod = availableMethods[0] ?? null;
		setSelectedAuthMethod(defaultMethod);

		// Set up auth options (empty values for user input)
		if (defaultMethod) {
			setAuthOptions(
				defaultMethod.options.map((opt) => ({
					key: opt.key,
					value: "",
					isSecret: opt.isSecret,
					isOptional: opt.isOptional,
				})),
			);
		} else {
			setAuthOptions([]);
		}

		// Set up non-auth options, split into required and optional
		const allAuthKeys = getAllAuthOptionKeys(system);
		const nonAuthOptions = system.options
			.filter((opt) => !allAuthKeys.has(opt.key))
			.map((opt) => ({
				key: opt.key,
				value: opt.value,
				isSecret: opt.isSecret,
				isOptional: opt.isOptional,
			}));
		setRequiredOtherOptions(nonAuthOptions.filter((opt) => !opt.isOptional));
		setOptionalOtherOptions(nonAuthOptions.filter((opt) => opt.isOptional));

		setActiveStep(1);

		// A stored connection cannot become one of another tracker, so the next sign-in needs a new draft.
		if (
			draftConnectionId !== null &&
			system.workTrackingSystem !== selectedSystem?.workTrackingSystem
		) {
			await discardDraftConnection(draftConnectionId);
		}
	};

	const handleAuthMethodChange = (key: string) => {
		const availableMethods =
			selectedSystem?.availableAuthenticationMethods ?? [];
		const method = availableMethods.find((m) => m.key === key);
		if (method) {
			setSelectedAuthMethod(method);
			setAuthOptions(
				method.options.map((opt) => ({
					key: opt.key,
					value: "",
					isSecret: opt.isSecret,
					isOptional: opt.isOptional,
				})),
			);
		}
	};

	const handleAuthOptionChange = (key: string, value: string) => {
		setAuthOptions((prev) =>
			prev.map((opt) => (opt.key === key ? { ...opt, value } : opt)),
		);
	};

	const handleRequiredOtherOptionChange = (key: string, value: string) => {
		setRequiredOtherOptions((prev) =>
			prev.map((opt) => (opt.key === key ? { ...opt, value } : opt)),
		);
	};

	const allOptions = useMemo(
		() => [...authOptions, ...requiredOtherOptions, ...optionalOtherOptions],
		[authOptions, requiredOtherOptions, optionalOtherOptions],
	);

	const configInputsValid = useMemo(() => {
		const authValid = authOptions.every(
			(opt) => opt.isOptional || opt.value !== "",
		);
		const requiredOtherValid = requiredOtherOptions.every(
			(opt) => opt.value !== "",
		);
		return authValid && requiredOtherValid;
	}, [authOptions, requiredOtherOptions]);

	const buildConnectionDto =
		useCallback((): IWorkTrackingSystemConnection | null => {
			if (!selectedSystem || !selectedAuthMethod) return null;
			return {
				id: draftConnectionId ?? 0,
				name: connectionName,
				workTrackingSystem: selectedSystem.workTrackingSystem,
				options: allOptions,
				authenticationMethodKey: selectedAuthMethod.key,
				workTrackingSystemGetDataRetrievalDisplayName:
					selectedSystem.workTrackingSystemGetDataRetrievalDisplayName,
				additionalFieldDefinitions: [],
				writeBackMappingDefinitions: [],
			};
		}, [
			selectedSystem,
			selectedAuthMethod,
			connectionName,
			allOptions,
			draftConnectionId,
		]);

	const runValidation =
		useCallback((): Promise<IConnectionValidationResult> => {
			const dto = buildConnectionDto();
			if (!dto) return Promise.resolve({ isValid: false });

			return validateConnection(dto);
		}, [buildConnectionDto, validateConnection]);

	// The connection exists by now; a refusal leaves it with its create defaults, to be edited on Connection mapping.
	const storeChosenTypes = async (connectionId: number | null) => {
		if (!hasItemTypesStep || chosenTypes === null || connectionId === null) {
			return;
		}
		try {
			await connectionMappingService.setStartingTypes(
				connectionId,
				chosenTypes,
			);
		} catch (error) {
			setDraftConnectionId(connectionId);
			throw error;
		}
	};

	const handleCreate = async () => {
		const dto = buildConnectionDto();
		if (!dto) return;
		setSaving(true);
		clearValidationFeedback();
		try {
			const saved = await saveConnection(dto);
			await storeChosenTypes(saved.id);
			onComplete?.();
		} catch (error) {
			if (error instanceof ApiError && error.code !== 403) {
				setValidationError(`Could not save the connection: ${error.message}`);
				setValidationTechnicalDetails(error.technicalDetails ?? null);
			} else {
				setValidationError(UNEXPLAINED_SAVE_FAILURE_COPY);
			}
		} finally {
			setSaving(false);
		}
	};

	const ensureDraftConnectionId = async (): Promise<number | null> => {
		const dto = buildConnectionDto();
		if (!dto) {
			return null;
		}
		// Also a draft that is stored already: another address stored after the sign-in would drop it.
		const saved = await saveConnection(dto);
		if (saved.id === null) {
			return null;
		}
		setDraftConnectionId(saved.id);
		return saved.id;
	};

	const discardDraftConnection = async (
		connectionId: number,
	): Promise<void> => {
		// Forgotten first, so that a slow deletion cannot hand the draft to the next sign-in.
		setDraftConnectionId(null);
		try {
			await workTrackingSystemService.deleteWorkTrackingSystemConnection(
				connectionId,
			);
		} catch {
			// If deletion fails the draft is left behind; the user can retry.
		}
		forgetConfiguredConnections();
	};

	const startOAuthHandshake = async () => {
		clearValidationFeedback();
		setInlineMessage(null);
		setValidating(true);
		try {
			if (!selectedAuthMethod) {
				setValidationError(
					"Cannot start OAuth connect: missing system or auth method.",
				);
				return;
			}
			const connectionId = await ensureDraftConnectionId();
			if (connectionId === null) {
				setValidationError(
					"Could not save the connection before starting OAuth connect.",
				);
				return;
			}
			const { authorizationUrl } = await oauthService.initiateConnect(
				selectedAuthMethod.key,
				connectionId,
			);
			const result = await openOAuthPopup(authorizationUrl);
			switch (result.status) {
				case "success":
					goToNextStep();
					return;
				case "popup_blocked":
					setInlineMessage({ severity: "error", text: POPUP_BLOCKED_COPY });
					await discardDraftConnection(connectionId);
					return;
				case "cancelled":
					setInlineMessage({ severity: "info", text: CANCELLED_COPY });
					await discardDraftConnection(connectionId);
					return;
				case "error":
					setInlineMessage({
						severity: "error",
						text: result.reason ?? "OAuth failed.",
					});
					await discardDraftConnection(connectionId);
					return;
			}
		} catch (error) {
			const message =
				error instanceof ApiError
					? error.message
					: "Failed to start the OAuth connect flow.";
			setValidationError(message);
			setValidationTechnicalDetails(
				error instanceof ApiError ? (error.technicalDetails ?? null) : null,
			);
		} finally {
			setValidating(false);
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

		setValidating(true);
		clearValidationFeedback();
		try {
			const validation = await runValidation();
			if (validation.isValid) {
				goToNextStep();
			} else {
				// A refusal that came as a verdict explains itself just as a thrown one does; the
				// branch below already shows that explanation, and this one used to talk over it.
				setValidationError(validation.message ?? UNEXPLAINED_REFUSAL_COPY);
				setValidationTechnicalDetails(validation.technicalDetails ?? null);
			}
		} catch (error) {
			if (error instanceof ApiError && error.code !== 403) {
				setValidationError(error.message);
				setValidationTechnicalDetails(error.technicalDetails ?? null);
			} else {
				setValidationError(UNEXPLAINED_REFUSAL_COPY);
			}
		} finally {
			setValidating(false);
		}
	};

	const handleCancel = async () => {
		if (draftConnectionId !== null) {
			try {
				await workTrackingSystemService.deleteWorkTrackingSystemConnection(
					draftConnectionId,
				);
			} catch {
				// The draft will be left behind if the delete fails; safe to ignore.
			}
			forgetConfiguredConnections();
		}
		onCancel();
	};

	const handleBack = () => {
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
			{supportedSystems.map((system) => (
				<Button
					key={system.workTrackingSystem}
					variant="outlined"
					onClick={() => selectSystem(system)}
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
					authOptions.map((option) => (
						<TextField
							key={option.key}
							label={nameOfField(selectedAuthMethod, option.key)}
							type={option.isSecret ? "password" : "text"}
							fullWidth
							value={option.value}
							onChange={(e) =>
								handleAuthOptionChange(option.key, e.target.value)
							}
						/>
					))}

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

	const isNextDisabled = () => {
		if (stage === "configuration") return !configInputsValid || validating;
		if (stage === "itemTypes") return !itemTypesReady;
		return false;
	};

	return (
		<LoadingAnimation isLoading={loading} hasError={false}>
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
					<Button variant="outlined" onClick={handleCancel}>
						Cancel
					</Button>

					{activeStep > 0 && (
						<Button variant="outlined" onClick={handleBack}>
							Back
						</Button>
					)}

					{(stage === "configuration" || stage === "itemTypes") && (
						<Button
							variant="contained"
							onClick={handleNext}
							disabled={isNextDisabled()}
						>
							{validating && stage === "configuration"
								? "Validating..."
								: "Next"}
						</Button>
					)}

					{stage === "name" && (
						<ActionButton
							buttonText="Create"
							onClickHandler={handleCreate}
							buttonVariant="contained"
							disabled={connectionName === "" || saving}
						/>
					)}
				</Box>
			</Box>
		</LoadingAnimation>
	);
};

export default CreateConnectionWizard;
