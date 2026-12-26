import AddIcon from "@mui/icons-material/Add";
import { Alert, Box, Container, Tooltip, Typography } from "@mui/material";
import { useQueryClient } from "@tanstack/react-query";
import type React from "react";
import { useCallback, useContext, useEffect, useState } from "react";
import { useLocation, useNavigate } from "react-router";
import { LicenseTooltip } from "../../components/App/License/LicenseToolTip";
import ActionButton from "../../components/Common/ActionButton/ActionButton";
import ReconnectBanner from "../../components/Common/Connections/ReconnectBanner";
import DataOverviewTable from "../../components/Common/DataOverviewTable/DataOverviewTable";
import FilterBar from "../../components/Common/FilterBar/FilterBar";
import LoadingAnimation from "../../components/Common/LoadingAnimation/LoadingAnimation";
import OnboardingStepper from "../../components/Common/OnboardingStepper/OnboardingStepper";
import {
	CONNECTIONS_REFUSED_MESSAGE,
	useForgetConfiguredConnections,
} from "../../hooks/useConfiguredConnections";
import { useLevels } from "../../hooks/useLevels";
import { useLicenseRestrictions } from "../../hooks/useLicenseRestrictions";
import { useRbac } from "../../hooks/useRbac";
import {
	listCouldNotBeLoaded,
	listOf,
	usePortfoliosQuery,
	useTeamsQuery,
	useUnitListsChanged,
} from "../../hooks/useUnitLists";
import type { IFeatureOwner } from "../../models/IFeatureOwner";
import { inOrdinalOrder } from "../../models/Levels/Level";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	TEAM_LEVEL,
	type UpperLevelOfList,
} from "../../models/Mapping/UnitLevel";
import type { Portfolio } from "../../models/Portfolio/Portfolio";
import type { Team } from "../../models/Team/Team";
import { TERMINOLOGY_KEYS } from "../../models/TerminologyKeys";
import { isUpperLevel, newUnitAddress } from "../../models/Units/unitAddress";
import type { IWorkTrackingSystemConnection } from "../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	type IReportOwner,
	ownerReportQueryKeysOf,
	reportsQueryKeyOf,
} from "../../modules/reports";
import { ApiError } from "../../services/Api/ApiError";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../services/Api/UsageDataEventName";
import { useTerminology } from "../../services/TerminologyContext";
import { useUsageDataReporter } from "../../services/UsageData/usageDataReporter";
import { reportFailedNavigation } from "../../utils/navigation";
import { useTopLevelChanges } from "../Settings/Organization/useTopLevelChanges";
import ConnectFirstHint from "./ConnectFirstHint";
import OwnerDeleteDialog from "./OwnerDeleteDialog";
import UnitsOfLevelTable from "./UnitsOfLevelTable";

/** The unit whose reports go with it: a Team on the Teams level, an upper unit on the level its list shows. */
const ownerOfDeletion = (
	type: "portfolio" | "team",
	upperLevel: number | undefined,
	id: number,
): IReportOwner | undefined => {
	if (type === "team") return { level: TEAM_LEVEL, id };
	return upperLevel === undefined ? undefined : { level: upperLevel, id };
};

const NO_TEAMS: Team[] = [];
const NO_PORTFOLIOS: Portfolio[] = [];

const OverviewDashboard: React.FC = () => {
	const teamsRead = useTeamsQuery();
	const portfoliosRead = usePortfoliosQuery();
	const levels = useLevels();
	const { hasLevelAbove } = levels;
	const unitListsChanged = useUnitListsChanged();
	const teams = listOf(teamsRead) ?? NO_TEAMS;
	const knownPortfolios = listOf(portfoliosRead);
	const portfolios = knownPortfolios ?? NO_PORTFOLIOS;
	const [connections, setConnections] = useState<
		IWorkTrackingSystemConnection[]
	>([]);
	const [connectionsRefused, setConnectionsRefused] = useState(false);
	const rbac = useRbac();
	// The connections and a delete in progress are this page's own; the lists are shared and come from their reads.
	const [connectionsLoading, setConnectionsLoading] = useState(true);
	const [isDeleting, setIsDeleting] = useState(false);
	const [ownError, setOwnError] = useState(false);
	// Each level above the Teams shows its own loading and failure looks in its table, so only the page's own reads
	// and the Teams hold up the whole page.
	const isLoading = connectionsLoading || isDeleting || teamsRead.isLoading;
	const hasError = ownError || listCouldNotBeLoaded(teamsRead);
	const [deleteDialogOpen, setDeleteDialogOpen] = useState<boolean>(false);
	const [selectedItem, setSelectedItem] = useState<Portfolio | Team | null>(
		null,
	);
	const [deleteType, setDeleteType] = useState<"portfolio" | "team" | null>(
		null,
	);
	const [deleteLevel, setDeleteLevel] = useState<UpperLevelOfList>();

	const location = useLocation();
	const navigate = useNavigate();
	const queryParams = new URLSearchParams(location.search);
	const initialFilterText = queryParams.get("filter") ?? "";
	const [filterText, setFilterText] = useState(initialFilterText);

	const queryClient = useQueryClient();
	const forgetConfiguredConnections = useForgetConfiguredConnections();
	const { getTerm } = useTerminology();
	const teamTerm = getTerm(TERMINOLOGY_KEYS.TEAM);
	const portfolioTerm = getTerm(TERMINOLOGY_KEYS.PORTFOLIO);
	const connectionTerm = getTerm(TERMINOLOGY_KEYS.WORK_TRACKING_SYSTEM);

	const { unitService, workTrackingSystemService } =
		useContext(ApiServiceContext);
	const reportUsage = useUsageDataReporter();
	const {
		status: licenseCheckStatus,
		canCreatePortfolio,
		canCreateTeam,
		maxTeamsWithoutPremium,
		licenseStatus,
	} = useLicenseRestrictions();
	const { removeTheLevel } = useTopLevelChanges(
		rbac.isSystemAdmin,
		levels.askAgain,
	);

	const hasConnections = connections.length > 0;
	const hasTeams = teams.length > 0;
	// An unknown list counts as empty, which would ask a finished installation to add a unit it already has.
	// Without a Team that is the next step whatever the levels are, so only then need they not be known.
	const canTellWhatIsMissing =
		knownPortfolios !== undefined && (!hasTeams || !levels.isLoading);

	const fetchConnections = useCallback(async () => {
		try {
			const connectionData = await workTrackingSystemService
				.getConfiguredWorkTrackingSystems()
				.then((connectionList) => {
					setConnectionsRefused(false);
					return connectionList;
				})
				.catch((error: unknown) => {
					if (error instanceof ApiError && error.code === 403) {
						setConnectionsRefused(true);
						return [];
					}

					throw error;
				});
			setConnections(connectionData);
			setConnectionsLoading(false);
		} catch (error) {
			console.error("Error fetching overview data:", error);
			setOwnError(true);
		}
	}, [workTrackingSystemService]);

	useEffect(() => {
		fetchConnections().catch((error) => {
			console.error("Error fetching overview data:", error);
		});
	}, [fetchConnections]);

	const handlePortfolioDelete = (
		portfolio: IFeatureOwner,
		level: UpperLevelOfList,
	) => {
		setSelectedItem(portfolio as Portfolio);
		setDeleteType("portfolio");
		setDeleteLevel(level);
		setDeleteDialogOpen(true);
	};

	const handleTeamDelete = (team: IFeatureOwner) => {
		setSelectedItem(team as Team);
		setDeleteType("team");
		setDeleteDialogOpen(true);
	};

	const closeDeleteDialog = useCallback(() => {
		setDeleteDialogOpen(false);
		setSelectedItem(null);
		setDeleteType(null);
	}, []);

	/** Reports go with their unit, so nothing may answer for them from memory afterwards. */
	const forgetReportsOf = (owner: IReportOwner) => {
		queryClient.removeQueries({ queryKey: reportsQueryKeyOf(owner) });
		queryClient.removeQueries({ queryKey: ownerReportQueryKeysOf(owner) });
	};

	const deletionOwner =
		selectedItem && deleteType
			? ownerOfDeletion(deleteType, deleteLevel, selectedItem.id)
			: undefined;

	const handleConfirmDelete = async () => {
		if (!selectedItem || !deleteType) return;

		try {
			setIsDeleting(true);
			if (deleteType === "portfolio" && deleteLevel !== undefined) {
				await unitService.deleteUnit(deleteLevel, selectedItem.id);
				reportUsage({ name: UsageDataEventName.PortfolioDeleted });
			} else if (deleteType === "team") {
				await unitService.deleteUnit(TEAM_LEVEL, selectedItem.id);
				reportUsage({ name: UsageDataEventName.TeamDeleted });
			}
			if (deletionOwner !== undefined) forgetReportsOf(deletionOwner);
			await unitListsChanged();
		} catch (error) {
			console.error(`Error deleting ${deleteType}:`, error);
			setOwnError(true);
		} finally {
			setIsDeleting(false);
			closeDeleteDialog();
		}
	};

	const handleFilterChange = (newFilterText: string) => {
		setFilterText(newFilterText);
		const params = new URLSearchParams(location.search);

		if (newFilterText) {
			params.set("filter", newFilterText);
		} else {
			params.delete("filter");
		}

		reportFailedNavigation(
			navigate(
				{
					pathname: location.pathname,
					search: params.toString(),
				},
				{ replace: true },
			),
		);
	};

	const handleAddTeam = () => {
		reportFailedNavigation(navigate(newUnitAddress(TEAM_LEVEL)));
		return Promise.resolve();
	};

	const hasPortfolios = portfolios.length > 0;
	const showRbacNoAccessAlert =
		rbac.isRbacEnabled && portfolios.length === 0 && teams.length === 0;
	const noAccessGuidance =
		rbac.summary.systemAdminDisplayNames &&
		rbac.summary.systemAdminDisplayNames.length > 0
			? `You currently do not have access to any teams or portfolios. Contact ${rbac.summary.systemAdminDisplayNames.join(", ")} to request access.`
			: "You currently do not have access to any teams or portfolios. Contact a System Admin to request access.";

	const addTeamButton = rbac.canCreateTeam && (
		<Tooltip
			title={
				rbac.isSystemAdmin && !hasConnections
					? `Create a ${connectionTerm} before adding a ${teamTerm}`
					: ""
			}
		>
			<span>
				<LicenseTooltip
					canUseFeature={canCreateTeam}
					checkStatus={licenseCheckStatus}
					defaultTooltip=""
					premiumExtraInfo={`Free users can only create up to ${maxTeamsWithoutPremium} teams`}
				>
					<span>
						<ActionButton
							buttonText={`Add ${teamTerm}`}
							startIcon={<AddIcon />}
							onClickHandler={handleAddTeam}
							buttonVariant="contained"
							disabled={
								!canCreateTeam || (rbac.isSystemAdmin && !hasConnections)
							}
						/>
					</span>
				</LicenseTooltip>
			</span>
		</Tooltip>
	);

	const upperLevelTable = (
		upperLevel: UpperLevelOfList,
		unitSingular: string,
		unitPlural: string,
	) => (
		<UnitsOfLevelTable
			key={upperLevel}
			upperLevel={upperLevel}
			unitSingular={unitSingular}
			unitPlural={unitPlural}
			filterText={filterText}
			canAdd={rbac.canCreatePortfolio}
			canEditRow={(row) => rbac.isPortfolioAdmin(row.id)}
			canDeleteRow={() => rbac.isSystemAdmin}
			canCloneRow={() => rbac.isSystemAdmin}
			onDelete={handlePortfolioDelete}
		/>
	);

	const teamsTable = (
		<DataOverviewTable
			data={teams}
			title={`${teamTerm}s`}
			api="teams"
			addButton={addTeamButton}
			onDelete={handleTeamDelete}
			filterText={filterText}
			canEditRow={(row) => rbac.isTeamAdmin(row.id)}
			canDeleteRow={() => rbac.isSystemAdmin}
			canCloneRow={() => rbac.isSystemAdmin}
		/>
	);

	// Highest level first; while the levels are unknown, the Portfolios and the Teams show as they always did.
	const levelsHighestFirst = levels.answer
		? inOrdinalOrder(levels.answer).reverse()
		: undefined;

	return (
		<LoadingAnimation isLoading={isLoading} hasError={hasError}>
			<Container maxWidth={false}>
				<FilterBar
					filterText={filterText}
					onFilterTextChange={handleFilterChange}
					data-testid="overview-filter-bar"
				/>

				{showRbacNoAccessAlert && (
					<Alert
						severity="info"
						sx={{ mt: 2 }}
						data-testid="rbac-no-access-alert"
					>
						{noAccessGuidance}
					</Alert>
				)}

				{!rbac.isLoading && rbac.isSystemAdmin && connectionsRefused && (
					<Alert
						severity="warning"
						sx={{ mt: 2 }}
						data-testid="connections-refused-alert"
					>
						{CONNECTIONS_REFUSED_MESSAGE}
					</Alert>
				)}

				{rbac.isSystemAdmin && !connectionsRefused && canTellWhatIsMissing && (
					<Box sx={{ mt: 2 }}>
						<OnboardingStepper
							hasConnections={hasConnections}
							connectionTerm={connectionTerm}
							hasTeams={hasTeams}
							hasPortfolios={hasPortfolios}
							canCreateTeam={canCreateTeam && rbac.canCreateTeam}
							canCreatePortfolio={canCreatePortfolio && rbac.canCreatePortfolio}
							licenseCheckStatus={licenseCheckStatus}
							teamTerm={teamTerm}
							portfolioTerm={portfolioTerm}
							hasPortfolioLevel={hasLevelAbove}
							levels={levels.answer}
							isSystemAdmin={rbac.isSystemAdmin}
							isPremium={licenseStatus?.canUsePremiumFeatures === true}
							onTeamsOnly={removeTheLevel}
						/>
					</Box>
				)}

				{rbac.isSystemAdmin &&
					connections
						.filter((connection) => connection.requiresReconnect === true)
						.map((connection) => (
							<Box key={`reconnect-${connection.id}`} sx={{ mt: 2 }}>
								<ReconnectBanner
									connection={connection}
									onReconnected={forgetConfiguredConnections}
								/>
							</Box>
						))}

				<Box
					sx={{
						mt: 2,
						mb: 3,
						display: "flex",
						justifyContent: "space-between",
						alignItems: "center",
						flexWrap: "wrap",
						gap: 2,
					}}
				>
					<Typography
						variant="h4"
						component="h1"
						sx={{ fontWeight: 600 }}
					></Typography>
					<Box
						sx={{
							display: "flex",
							flexDirection: "column",
							alignItems: "flex-end",
							gap: 1,
						}}
					>
						<ConnectFirstHint
							hasConnections={hasConnections}
							connectionsRefused={connectionsRefused}
							connectionTerm={connectionTerm}
						/>
					</Box>
				</Box>

				<Box
					sx={{
						display: "flex",
						flexDirection: "column",
						gap: 4,
					}}
				>
					{levelsHighestFirst ? (
						levelsHighestFirst.map((level) => {
							if (level.level === TEAM_LEVEL) {
								return <Box key={level.level}>{teamsTable}</Box>;
							}
							return isUpperLevel(level.level)
								? upperLevelTable(
										level.level,
										level.unitSingular,
										level.unitPlural,
									)
								: null;
						})
					) : (
						<>
							{hasLevelAbove &&
								upperLevelTable(
									LEVEL_ABOVE_THE_LEAF_UNITS,
									portfolioTerm,
									`${portfolioTerm}s`,
								)}
							{teamsTable}
						</>
					)}
				</Box>

				{selectedItem && deletionOwner !== undefined && (
					<OwnerDeleteDialog
						owner={deletionOwner}
						name={selectedItem.name}
						open={deleteDialogOpen}
						onConfirm={handleConfirmDelete}
						onCancel={closeDeleteDialog}
					/>
				)}
			</Container>
		</LoadingAnimation>
	);
};

export default OverviewDashboard;
