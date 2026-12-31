import {
	Alert,
	Container,
	FormControl,
	InputLabel,
	MenuItem,
	Select,
	type SelectChangeEvent,
	TextField,
	Typography,
} from "@mui/material";
import Grid from "@mui/material/Grid";
import Link from "@mui/material/Link";
import type React from "react";
import { useCallback, useEffect, useMemo, useState } from "react";
import { Link as RouterLink } from "react-router";
import { useBaseUrl } from "../../../hooks/useBaseUrl";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { connectionMappingPathFor } from "../../../models/Settings/settingsAreas";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import type { EnteredConnection } from "../../../models/WorkTracking/EnteredConnection";
import { nameOfTracker } from "../../../models/WorkTracking/nameOfTracker";
import type { TrackerTemplate } from "../../../models/WorkTracking/TrackerTemplate";
import type {
	IAuthenticationMethod,
	IWorkTrackingSystemConnection,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { IWorkTrackingSystemOption } from "../../../models/WorkTracking/WorkTrackingSystemOption";
import { useTerminology } from "../../../services/TerminologyContext";
import AuthMethodDropdown from "../Connections/AuthMethodDropdown";
import OAuthAuthForm from "../Connections/OAuthAuthForm";
import ReconnectBanner from "../Connections/ReconnectBanner";
import CouldNotLoad from "../CouldNotLoad/CouldNotLoad";
import LoadingAnimation from "../LoadingAnimation/LoadingAnimation";
import ValidationActions from "../ValidationActions/ValidationActions";
import ConnectionAuthSection from "./ConnectionAuthSection";
import {
	addressOf,
	CONNECTION_COPY,
	emptyOptionsOf,
	fieldsOfNewConnection,
	fieldsOfStoredConnection,
	isOAuthMethod,
	judgeConnectionForm,
	keepsStoredSecrets,
	type LoadedSignIn,
	signInWordsOf,
	withValue,
} from "./connectionFormRules";
import OAuthPremiumNotice from "./OAuthPremiumNotice";
import SecretHandlingNotice, {
	containsSecretField,
} from "./SecretHandlingNotice";
import { useConnectionSave } from "./useConnectionSave";

/** A stored connection together with the ways its tracker offers to sign in. */
export type ConnectionWithSignIns = EnteredConnection &
	Pick<
		IWorkTrackingSystemConnection,
		| "availableAuthenticationMethods"
		| "requiresReconnect"
		| "grantedRights"
		| "needsWriteConsent"
	>;

interface ModifyConnectionSettingsProps {
	title: string;
	getSupportedSystems: () => Promise<TrackerTemplate[]>;
	getConnectionSettings: () => Promise<ConnectionWithSignIns | null>;
	saveConnectionSettings: (connection: EnteredConnection) => Promise<unknown>;
	onSaved?: () => void;
	validateConnectionSettings: (
		connection: EnteredConnection,
	) => Promise<IConnectionValidationResult>;
	disableSave?: boolean;
	saveTooltip?: string;
}

const ModifyConnectionSettings: React.FC<ModifyConnectionSettingsProps> = ({
	title,
	getSupportedSystems,
	getConnectionSettings,
	saveConnectionSettings,
	onSaved,
	validateConnectionSettings,
	disableSave = false,
	saveTooltip = "",
}) => {
	const [loading, setLoading] = useState(true);
	const [loadFailed, setLoadFailed] = useState(false);
	const [name, setName] = useState("");
	const [selectedWorkTrackingSystem, setSelectedWorkTrackingSystem] =
		useState<ConnectionWithSignIns | null>(null);
	const [selectedAuthMethod, setSelectedAuthMethod] =
		useState<IAuthenticationMethod | null>(null);
	const [loaded, setLoaded] = useState<LoadedSignIn>();
	const [authOptions, setAuthOptions] = useState<IWorkTrackingSystemOption[]>(
		[],
	);
	const [otherOptions, setOtherOptions] = useState<IWorkTrackingSystemOption[]>(
		[],
	);
	const [supportedSystems, setSupportedSystems] = useState<TrackerTemplate[]>(
		[],
	);
	const isEditMode = loaded !== undefined;
	const { getTerm } = useTerminology();
	const workTrackingSystemTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEM);
	const { licenseStatus } = useLicenseRestrictions();
	const canUsePremiumFeatures = licenseStatus?.canUsePremiumFeatures ?? true;
	const baseUrl = useBaseUrl();

	const showFieldsOfNewConnection = useCallback((system: TrackerTemplate) => {
		const fields = fieldsOfNewConnection(system);
		setSelectedWorkTrackingSystem({
			...system,
			id: null,
			authenticationMethodKey: fields.method?.key ?? "",
		});
		setName(system.name);
		setSelectedAuthMethod(fields.method);
		setAuthOptions(fields.authOptions);
		setOtherOptions(fields.otherOptions);
	}, []);

	const showAuthSection = useMemo(() => {
		const methods =
			selectedWorkTrackingSystem?.availableAuthenticationMethods ?? [];
		if (methods.length === 0) return false;
		if (methods.length === 1 && methods[0].options.length === 0) return false;
		return true;
	}, [selectedWorkTrackingSystem]);

	const fetchData = useCallback(
		async (isStillWanted: () => boolean) => {
			setLoading(true);
			setLoadFailed(false);
			try {
				const [systems, existingConnection] = await Promise.all([
					getSupportedSystems(),
					getConnectionSettings(),
				]);

				if (!isStillWanted()) {
					return;
				}
				setSupportedSystems(systems);

				if (existingConnection) {
					// Edit mode
					setName(existingConnection.name);
					setSelectedWorkTrackingSystem(existingConnection);

					const fields = fieldsOfStoredConnection(existingConnection);
					setSelectedAuthMethod(fields.method);
					setLoaded({
						methodKey: existingConnection.authenticationMethodKey,
						address: addressOf(fields.method, existingConnection.options),
						concurrencyToken: existingConnection.concurrencyToken,
					});

					setAuthOptions(fields.authOptions);
					setOtherOptions(fields.otherOptions);
				} else if (systems.length > 0) {
					// Create mode — select the first system as default
					setLoaded(undefined);
					showFieldsOfNewConnection(systems[0]);
				}
			} catch (error) {
				console.error("Error fetching connection data:", error);
				setLoadFailed(true);
			} finally {
				setLoading(false);
			}
		},
		[getSupportedSystems, getConnectionSettings, showFieldsOfNewConnection],
	);

	useEffect(() => {
		let isOpen = true;
		fetchData(() => isOpen).catch((error) => {
			console.error("Error fetching connection data:", error);
		});
		return () => {
			isOpen = false;
		};
	}, [fetchData]);

	const allOptions = useMemo(
		() => [...authOptions, ...otherOptions],
		[authOptions, otherOptions],
	);

	const forgetSignInRights = useCallback(() => {
		setSelectedWorkTrackingSystem((current) =>
			current === null
				? null
				: {
						...current,
						grantedRights: undefined,
						needsWriteConsent: undefined,
					},
		);
	}, []);

	// A sign-in may have changed the rights, so when the connection cannot be read
	// again the rights and warning from before it must not look current.
	const reloadConnection = useCallback(async () => {
		try {
			const refreshed = await getConnectionSettings();
			if (refreshed === null) {
				forgetSignInRights();
				return;
			}
			setSelectedWorkTrackingSystem(refreshed);
		} catch (error) {
			console.error("Error reloading connection data:", error);
			forgetSignInRights();
		}
	}, [getConnectionSettings, forgetSignInRights]);

	const signInForm = {
		method: selectedAuthMethod,
		options: allOptions,
		loaded,
	};
	const { canSave, addressNote } = judgeConnectionForm({ name, ...signInForm });

	const {
		validationErrorMessage,
		validationTechnicalDetails,
		clearValidationFeedback,
		handleSave,
	} = useConnectionSave({
		name,
		selectedWorkTrackingSystem,
		selectedAuthMethod,
		allOptions,
		loaded,
		validateConnectionSettings,
		saveConnectionSettings,
		onSaved,
	});

	const handleSystemChange = (event: SelectChangeEvent<string>) => {
		clearValidationFeedback();
		const system = supportedSystems.find(
			(s) => s.workTrackingSystem === event.target.value,
		);
		if (system) {
			showFieldsOfNewConnection(system);
		}
	};

	const handleAuthMethodKeyChange = (key: string) => {
		clearValidationFeedback();
		const availableMethods =
			selectedWorkTrackingSystem?.availableAuthenticationMethods ?? [];
		const method = availableMethods.find((m) => m.key === key);
		if (method) {
			setSelectedAuthMethod(method);
			setAuthOptions(emptyOptionsOf(method));
		}
	};

	const handleAuthOptionChange = (
		changedOption: IWorkTrackingSystemOption,
		newValue: string,
	) => {
		clearValidationFeedback();
		setAuthOptions((prev) => withValue(prev, changedOption.key, newValue));
	};

	const handleOtherOptionChange = (
		changedOption: IWorkTrackingSystemOption,
		newValue: string,
	) => {
		clearValidationFeedback();
		setOtherOptions((prev) => withValue(prev, changedOption.key, newValue));
	};

	const handleNameChange = (event: React.ChangeEvent<HTMLInputElement>) => {
		clearValidationFeedback();
		setName(event.target.value);
	};

	const signInWords = signInWordsOf(
		selectedWorkTrackingSystem?.workTrackingSystem,
	);
	const usesOAuth = isOAuthMethod(selectedAuthMethod);
	const showAuthFields =
		showAuthSection &&
		(!usesOAuth || canUsePremiumFeatures) &&
		authOptions.length > 0;
	const showOAuthUpgradeNotice =
		showAuthSection && usesOAuth && !canUsePremiumFeatures;
	const showOAuthConnectForm =
		showAuthSection && usesOAuth && canUsePremiumFeatures;
	const showSecretHandlingNotice = containsSecretField(
		showAuthFields ? allOptions : otherOptions,
	);
	const lockOAuthField = isEditMode && usesOAuth;
	// The rights belong to the saved sign-in, so they say nothing once another method is picked.
	const savedSignInRights =
		selectedAuthMethod?.key === loaded?.methodKey
			? selectedWorkTrackingSystem?.grantedRights
			: undefined;
	// The defaults are edited per level on Connection mapping; this page only points there.
	const connectionMappingPath =
		isEditMode && selectedWorkTrackingSystem?.id != null
			? connectionMappingPathFor(selectedWorkTrackingSystem.id)
			: undefined;

	if (loadFailed) {
		return (
			<Container maxWidth={false}>
				<Typography variant="h4" sx={{ mb: 2 }}>
					{title}
				</Typography>
				<CouldNotLoad
					message={CONNECTION_COPY.formNotLoaded}
					buttonText="Retry"
					onTryAgain={() => {
						fetchData(() => true).catch(() => undefined);
					}}
				/>
			</Container>
		);
	}

	return (
		<LoadingAnimation isLoading={loading} hasError={false}>
			<Container maxWidth={false}>
				<Grid container spacing={3}>
					<Grid size={{ xs: 12 }}>
						<Typography variant="h4">{title}</Typography>
					</Grid>

					{isEditMode &&
						selectedWorkTrackingSystem?.requiresReconnect === true && (
							<Grid size={{ xs: 12 }}>
								<ReconnectBanner
									connection={selectedWorkTrackingSystem}
									onReconnected={reloadConnection}
								/>
							</Grid>
						)}

					<Grid size={{ xs: 12, md: 6 }}>
						<TextField
							label="Connection Name"
							fullWidth
							value={name}
							onChange={handleNameChange}
						/>
					</Grid>

					{!isEditMode && (
						<Grid size={{ xs: 12, md: 6 }}>
							<FormControl fullWidth>
								<InputLabel id="connection-work-tracking-system-label">{`Select ${workTrackingSystemTerm}`}</InputLabel>
								<Select
									labelId="connection-work-tracking-system-label"
									value={selectedWorkTrackingSystem?.workTrackingSystem ?? ""}
									onChange={handleSystemChange}
									label={`Select ${workTrackingSystemTerm}`}
								>
									{supportedSystems.map((system) => (
										<MenuItem
											key={system.workTrackingSystem}
											value={system.workTrackingSystem}
										>
											{nameOfTracker(system.workTrackingSystem)}
										</MenuItem>
									))}
								</Select>
							</FormControl>
						</Grid>
					)}

					{isEditMode && (
						<Grid size={{ xs: 12, md: 6 }}>
							<TextField
								label={workTrackingSystemTerm}
								fullWidth
								disabled
								value={
									selectedWorkTrackingSystem
										? nameOfTracker(
												selectedWorkTrackingSystem.workTrackingSystem,
											)
										: ""
								}
								slotProps={{ input: { readOnly: true } }}
							/>
						</Grid>
					)}

					{(selectedWorkTrackingSystem?.availableAuthenticationMethods
						?.length ?? 0) > 1 && (
						<Grid size={{ xs: 12, md: 6 }}>
							<AuthMethodDropdown
								methods={
									selectedWorkTrackingSystem?.availableAuthenticationMethods ??
									[]
								}
								selectedKey={selectedAuthMethod?.key ?? ""}
								canUsePremiumFeatures={canUsePremiumFeatures}
								label={signInWords.choice}
								onChange={handleAuthMethodKeyChange}
							/>
						</Grid>
					)}

					{showSecretHandlingNotice && (
						<Grid size={{ xs: 12 }}>
							<SecretHandlingNotice />
						</Grid>
					)}

					{showOAuthUpgradeNotice && <OAuthPremiumNotice />}

					{showAuthFields && (
						<ConnectionAuthSection
							title={signInWords.fields}
							authOptions={authOptions}
							selectedAuthMethod={selectedAuthMethod}
							keepsStoredSecrets={keepsStoredSecrets(signInForm)}
							lockOAuthField={lockOAuthField}
							addressNote={addressNote}
							grantedRights={savedSignInRights}
							onOptionChange={handleAuthOptionChange}
						/>
					)}

					{showOAuthConnectForm && (
						<Grid size={{ xs: 12 }}>
							<OAuthAuthForm
								connectionId={selectedWorkTrackingSystem?.id ?? 0}
								providerKey={selectedAuthMethod?.key ?? ""}
								baseUrl={baseUrl}
							/>
						</Grid>
					)}

					{/* Other Options */}
					{otherOptions.length > 0 && (
						<Grid size={{ xs: 12 }}>
							<Typography
								variant="subtitle2"
								color="text.secondary"
								sx={{ mb: 1 }}
							>
								Options
							</Typography>
							<Grid container spacing={2}>
								{otherOptions.map((option) => (
									<Grid size={{ xs: 12, md: 6 }} key={option.key}>
										<TextField
											label={option.key}
											type={option.isSecret ? "password" : "text"}
											fullWidth
											value={option.value}
											onChange={(e) =>
												handleOtherOptionChange(option, e.target.value)
											}
										/>
									</Grid>
								))}
							</Grid>
						</Grid>
					)}

					{connectionMappingPath && (
						<Grid size={{ xs: 12 }}>
							<Typography variant="body2">
								<Link component={RouterLink} to={connectionMappingPath}>
									Mapping and level defaults: Organization › Connection mapping
									›
								</Link>
							</Typography>
						</Grid>
					)}

					{/* Validation + Save Actions */}
					{validationErrorMessage && (
						<Grid size={{ xs: 12 }}>
							<Alert severity="error">
								<Typography variant="body2">
									{validationErrorMessage}
								</Typography>
								{validationTechnicalDetails && (
									<Typography
										variant="caption"
										sx={{ display: "block", mt: 1 }}
									>
										{validationTechnicalDetails}
									</Typography>
								)}
							</Alert>
						</Grid>
					)}

					<Grid
						size={{ xs: 12 }}
						sx={{
							display: "flex",
							gap: 2,
							justifyContent: "flex-end",
						}}
					>
						<ValidationActions
							onSave={handleSave}
							inputsValid={canSave}
							validationFailedMessage={undefined}
							disableSave={disableSave}
							saveTooltip={saveTooltip}
						/>
					</Grid>
				</Grid>
			</Container>
		</LoadingAnimation>
	);
};

export default ModifyConnectionSettings;
