import { Alert, Container, Link, Typography } from "@mui/material";
import type React from "react";
import { useContext, useState } from "react";
import { Link as RouterLink, useNavigate, useParams } from "react-router";
import { LICENSE_CHECK_FAILED_MESSAGE } from "../../../components/App/License/licenseCheckCopy";
import CreateUpperUnitWizard from "../../../components/Common/CreateWizards/CreateUpperUnitWizard";
import ModifyUpperUnitSettings from "../../../components/Common/ProjectSettings/ModifyUpperUnitSettings";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { useLevelsLoader } from "../../../hooks/useLevels";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useRefreshPermissions } from "../../../hooks/useRbac";
import { useRbacGate } from "../../../hooks/useRbacGate";
import {
	useTeamsLoader,
	useUnitListsChanged,
} from "../../../hooks/useUnitLists";
import { useWords } from "../../../hooks/useWords";
import { placeOfLevel } from "../../../models/Levels/Level";
import type { UpperUnitLevel } from "../../../models/Mapping/UnitLevel";
import type { IPortfolioSettings } from "../../../models/Portfolio/PortfolioSettings";
import {
	unitAddress,
	upperLevelOfAddress,
} from "../../../models/Units/unitAddress";
import {
	CONNECTIONS_NOT_LOADED_MESSAGE,
	fillsLevel,
} from "../../../models/WorkTracking/levelReach";
import { unitConnectionsOf } from "../../../modules/connections";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { reportFailedNavigation } from "../../../utils/navigation";
import UpperUnitUnavailable from "../Detail/UpperUnitUnavailable";

const EditUpperUnitOnItsLevel: React.FC<{
	readonly unitLevel: UpperUnitLevel;
}> = ({ unitLevel }) => {
	const { id } = useParams<{ id?: string }>();
	const isNewUnit = id === undefined;
	const gate = useRbacGate({ kind: "systemAdmin" });
	const reportUsage = useUsageDataReporter();
	const refreshPermissions = useRefreshPermissions();
	const unitListsChanged = useUnitListsChanged();
	const getAllTeams = useTeamsLoader();
	const loadLevels = useLevelsLoader();

	const cloneFromId = Number.parseInt(
		new URLSearchParams(globalThis.location.search).get("cloneFrom") ?? "",
		10,
	);
	const hasCloneSource = !Number.isNaN(cloneFromId);
	const useWizard = isNewUnit && !hasCloneSource;

	const [connectionsLoadFailed, setConnectionsLoadFailed] = useState(false);

	const navigate = useNavigate();
	const { unitService, connectionsApi } = useContext(ApiServiceContext);
	const { status, canCreatePortfolio } = useLicenseRestrictions();
	const { unit } = useWords();
	const unitSingular = unit(unitLevel)?.unitSingular;

	const action = isNewUnit ? "Create" : "Update";
	const pageTitle = unitSingular ? `${action} ${unitSingular}` : action;

	const loadUnitSettings = async (): Promise<IPortfolioSettings> => {
		if (id !== undefined) {
			return await unitService.getUnitSettings(
				unitLevel,
				Number.parseInt(id, 10),
			);
		}

		const sourceSettings = await unitService.getUnitSettings(
			unitLevel,
			cloneFromId,
		);
		return {
			...sourceSettings,
			id: 0,
			name: `Copy of ${sourceSettings.name}`,
		};
	};

	const getWorkTrackingSystems = async () => {
		try {
			const [configured, levels] = await Promise.all([
				connectionsApi.getConnections().then(unitConnectionsOf),
				loadLevels(),
			]);
			const place = placeOfLevel(levels, unitLevel);
			if (place === undefined) {
				throw new Error(`The structure has no level ${unitLevel}.`);
			}
			return configured.filter((connection) => fillsLevel(connection, place));
		} catch (error) {
			setConnectionsLoadFailed(true);
			throw error;
		}
	};

	const validateProjectSettings = async (
		updatedProjectSettings: IPortfolioSettings,
	) => {
		return await unitService.validateUnit(unitLevel, updatedProjectSettings);
	};

	const saveProjectSettings = async (updatedSettings: IPortfolioSettings) => {
		let savedSettings: IPortfolioSettings;
		if (isNewUnit) {
			savedSettings = await unitService.createUnit(unitLevel, updatedSettings);
			reportUsage({ name: UsageDataEventName.PortfolioCreated });
			await refreshPermissions();
			await unitListsChanged();
			await unitService.refreshUnit(unitLevel, savedSettings.id);
			reportFailedNavigation(
				navigate(unitAddress(unitLevel, savedSettings.id, "settings")),
			);
		} else {
			savedSettings = await unitService.saveUnit(unitLevel, updatedSettings);
			await unitListsChanged();
			reportFailedNavigation(
				navigate(unitAddress(unitLevel, savedSettings.id)),
			);
		}
		return savedSettings;
	};

	const getConnections = async () => {
		return unitConnectionsOf(await connectionsApi.getConnections());
	};

	const wizardSaveUnitSettings = async (
		updatedSettings: IPortfolioSettings,
	) => {
		const savedSettings = await unitService.createUnit(
			unitLevel,
			updatedSettings,
		);
		reportUsage({ name: UsageDataEventName.PortfolioCreated });
		await refreshPermissions();
		await unitListsChanged();
		await unitService.refreshUnit(unitLevel, savedSettings.id);
		reportFailedNavigation(
			navigate(unitAddress(unitLevel, savedSettings.id, "metrics")),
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
					data-testid="portfolio-edit-no-access-alert"
				>
					You don't have permission to access this page.{" "}
					<Link component={RouterLink} to="/">
						Back to Overview
					</Link>
				</Alert>
			</Container>
		);
	}

	if (connectionsLoadFailed && !useWizard) {
		return (
			<Container maxWidth={false}>
				<Alert severity="error" sx={{ mb: 2 }}>
					{CONNECTIONS_NOT_LOADED_MESSAGE}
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
					<CreateUpperUnitWizard
						level={unitLevel}
						getConnections={getConnections}
						validateUnitSettings={validateProjectSettings}
						saveUnitSettings={wizardSaveUnitSettings}
						onCancel={() => navigate("/")}
					/>
				</Container>
			</SnackbarErrorHandler>
		);
	}

	return (
		<SnackbarErrorHandler>
			<ModifyUpperUnitSettings
				level={unitLevel}
				title={pageTitle}
				getProjectSettings={loadUnitSettings}
				getWorkTrackingSystems={getWorkTrackingSystems}
				getAllTeams={getAllTeams}
				validateProjectSettings={validateProjectSettings}
				saveProjectSettings={saveProjectSettings}
				disableSave={isNewUnit ? !canCreatePortfolio : undefined}
				isNew={isNewUnit}
				notSavedReason={
					isNewUnit && status === "failed"
						? LICENSE_CHECK_FAILED_MESSAGE
						: undefined
				}
			/>
		</SnackbarErrorHandler>
	);
};

/** An address that names no level above the Teams finds no upper unit to create or change. */
const EditUpperUnit: React.FC = () => {
	const { level } = useParams<{ level?: string }>();
	const unitLevel = upperLevelOfAddress(level);
	if (unitLevel === undefined) {
		return (
			<Container maxWidth={false}>
				<UpperUnitUnavailable />
			</Container>
		);
	}

	return <EditUpperUnitOnItsLevel unitLevel={unitLevel} />;
};

export default EditUpperUnit;
