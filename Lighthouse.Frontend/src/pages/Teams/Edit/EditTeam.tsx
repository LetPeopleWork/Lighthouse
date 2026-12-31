import { Alert, Container, Link, Typography } from "@mui/material";
import type React from "react";
import { useContext } from "react";
import { Link as RouterLink, useNavigate, useParams } from "react-router";
import { LICENSE_CHECK_FAILED_MESSAGE } from "../../../components/App/License/licenseCheckCopy";
import CreateLeafUnitWizard from "../../../components/Common/CreateWizards/CreateLeafUnitWizard";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import ModifyTeamSettings from "../../../components/Common/Team/ModifyTeamSettings";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useRefreshPermissions } from "../../../hooks/useRbac";
import { useRbacGate } from "../../../hooks/useRbacGate";
import { useRefinementSetUpReporter } from "../../../hooks/useRefinementSetUpReporter";
import { useUnitListsChanged } from "../../../hooks/useUnitLists";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import type { ITeamSettings } from "../../../models/Team/TeamSettings";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { unitAddress } from "../../../models/Units/unitAddress";
import { unitConnectionsOf } from "../../../modules/connections";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { reportFailedNavigation } from "../../../utils/navigation";

const refreshFailed = (error: unknown) => {
	console.error("Error requesting a team data update:", error);
};

const EditTeamPage: React.FC = () => {
	const { id } = useParams<{ id?: string }>();
	const isNewTeam = id === undefined;
	const navigate = useNavigate();
	const gate = useRbacGate({ kind: "systemAdmin" });
	const reportUsage = useUsageDataReporter();
	const refreshPermissions = useRefreshPermissions();
	const unitListsChanged = useUnitListsChanged();
	const { settingsLoaded, settingsSaved } = useRefinementSetUpReporter();

	const cloneFromId = Number.parseInt(
		new URLSearchParams(globalThis.location.search).get("cloneFrom") ?? "",
		10,
	);
	const hasCloneSource = !Number.isNaN(cloneFromId);
	const useWizard = isNewTeam && !hasCloneSource;

	const { getTerm } = useTerminology();
	const teamTerm = getTerm(TERMINOLOGY_KEYS.TEAM);

	const pageTitle = isNewTeam ? `Create ${teamTerm}` : `Update ${teamTerm}`;
	const { teamService, unitService, connectionsApi } =
		useContext(ApiServiceContext);

	const { status, canCreateTeam, canUpdateTeamData } = useLicenseRestrictions();

	const canSave = isNewTeam ? canCreateTeam : canUpdateTeamData;

	const validateTeamSettings = (updatedTeamSettings: ITeamSettings) =>
		teamService.validateTeamSettings(updatedTeamSettings);

	const saveTeamSettings = async (updatedSettings: ITeamSettings) => {
		let newSettings: ITeamSettings;
		if (isNewTeam) {
			// A clone copies refinement states somebody already chose, so creating a Team never counts as setting it up.
			newSettings = await unitService.createUnit(TEAM_LEVEL, updatedSettings);
			reportUsage({ name: UsageDataEventName.TeamCreated });
			await refreshPermissions();
			await unitListsChanged();
			await unitService
				.refreshUnit(TEAM_LEVEL, newSettings.id)
				.catch(refreshFailed);
			reportFailedNavigation(
				navigate(unitAddress(TEAM_LEVEL, newSettings.id, "settings")),
			);
		} else {
			const updated = await unitService.saveUnit(TEAM_LEVEL, updatedSettings);
			await unitListsChanged();
			newSettings = settingsSaved(updated);
			reportFailedNavigation(navigate(unitAddress(TEAM_LEVEL, newSettings.id)));
		}
		return newSettings;
	};

	const getTeamSettings = async (): Promise<ITeamSettings> => {
		if (id !== undefined) {
			return settingsLoaded(
				await unitService.getUnitSettings(TEAM_LEVEL, Number.parseInt(id, 10)),
			);
		}

		const sourceSettings = await unitService.getUnitSettings(
			TEAM_LEVEL,
			cloneFromId,
		);
		return {
			...sourceSettings,
			id: 0,
			name: `Copy of ${sourceSettings.name}`,
		};
	};

	const getWorkTrackingSystems = async () => {
		const systems = unitConnectionsOf(await connectionsApi.getConnections());
		return systems;
	};

	const getConnections = async () => {
		return unitConnectionsOf(await connectionsApi.getConnections());
	};

	const wizardSaveTeamSettings = async (updatedSettings: ITeamSettings) => {
		const newSettings = await unitService.createUnit(
			TEAM_LEVEL,
			updatedSettings,
		);
		reportUsage({ name: UsageDataEventName.TeamCreated });
		await refreshPermissions();
		await unitListsChanged();
		await unitService
			.refreshUnit(TEAM_LEVEL, newSettings.id)
			.catch(refreshFailed);
		reportFailedNavigation(
			navigate(unitAddress(TEAM_LEVEL, newSettings.id, "metrics")),
		);
	};

	if (gate.isLoading) {
		return null;
	}

	if (!gate.allowed) {
		return (
			<Container maxWidth={false}>
				<Alert
					severity="info"
					sx={{ mb: 2 }}
					data-testid="team-edit-no-access-alert"
				>
					You don't have permission to access this page.{" "}
					<Link component={RouterLink} to="/">
						Back to Overview
					</Link>
				</Alert>
			</Container>
		);
	}

	if (useWizard) {
		return (
			<SnackbarErrorHandler>
				<Container maxWidth={false}>
					<Typography variant="h4" sx={{ mb: 2 }}>
						{pageTitle}
					</Typography>
					<CreateLeafUnitWizard
						getConnections={getConnections}
						validateUnitSettings={validateTeamSettings}
						saveUnitSettings={wizardSaveTeamSettings}
						onCancel={() => navigate("/")}
					/>
				</Container>
			</SnackbarErrorHandler>
		);
	}

	return (
		<SnackbarErrorHandler>
			<ModifyTeamSettings
				title={pageTitle}
				getWorkTrackingSystems={getWorkTrackingSystems}
				getTeamSettings={getTeamSettings}
				validateTeamSettings={validateTeamSettings}
				saveTeamSettings={saveTeamSettings}
				disableSave={!canSave}
				isNew={isNewTeam}
				notSavedReason={
					isNewTeam && status === "failed"
						? LICENSE_CHECK_FAILED_MESSAGE
						: undefined
				}
			/>
		</SnackbarErrorHandler>
	);
};

export default EditTeamPage;
