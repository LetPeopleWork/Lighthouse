import {
	Alert,
	Container,
	IconButton,
	Stack,
	Tab,
	Tabs,
	Tooltip,
} from "@mui/material";
import Grid from "@mui/material/Grid";
import type React from "react";
import { useCallback, useContext, useEffect, useRef, useState } from "react";
import { useNavigate, useParams } from "react-router";
import { LicenseTooltip } from "../../../components/App/License/LicenseToolTip";
import ScopedGroupMappingManager from "../../../components/Common/Authorization/ScopedGroupMappingManager";
import ScopedMembershipManager from "../../../components/Common/Authorization/ScopedMembershipManager";
import SystemWideRulesNotice from "../../../components/Common/Authorization/SystemWideRulesNotice";
import DetailHeader from "../../../components/Common/DetailHeader/DetailHeader";
import FeatureOwnerHeader from "../../../components/Common/FeatureOwnerHeader/FeatureOwnerHeader";
import LoadingAnimation from "../../../components/Common/LoadingAnimation/LoadingAnimation";
import FeatureWipQuickSetting from "../../../components/Common/QuickSettings/FeatureWipQuickSetting";
import SleQuickSetting from "../../../components/Common/QuickSettings/SleQuickSetting";
import SystemWipQuickSetting from "../../../components/Common/QuickSettings/SystemWipQuickSetting";
import ThroughputQuickSetting from "../../../components/Common/QuickSettings/ThroughputQuickSetting";
import QuickSettingsBar from "../../../components/Common/QuickSettingsBar/QuickSettingsBar";
import RefreshStatusIcon from "../../../components/Common/RefreshStatusIcon/RefreshStatusIcon";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import ModifyTeamSettings from "../../../components/Common/Team/ModifyTeamSettings";
import { useRefreshFeatureList } from "../../../hooks/useFeatureList";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useRbac } from "../../../hooks/useRbac";
import { useRefinementSetUpReporter } from "../../../hooks/useRefinementSetUpReporter";
import { useScopedAccess } from "../../../hooks/useScopedAccess";
import { useUnitListsChanged } from "../../../hooks/useUnitLists";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import type { Team } from "../../../models/Team/Team";
import type { ITeamSettings } from "../../../models/Team/TeamSettings";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { unitAddress } from "../../../models/Units/unitAddress";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import type { IUpdateStatus } from "../../../services/UpdateSubscriptionService";
import { useFeaturesHeldForUsageData } from "../../../services/UsageData/usageDataFeaturesHeld";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { fireAndForget } from "../../../utils/fireAndForget";
import { reportFailedNavigation } from "../../../utils/navigation";
import ReportsTab from "../../Common/Reports/ReportsTab";
import ReportView from "../../Common/Reports/ReportView";
import LeafUnitFeaturesView from "./LeafUnitFeaturesView";
import RefinementView from "./Refinement/RefinementView";
import TeamForecastView from "./TeamForecastView";
import TeamMetricsView from "./TeamMetricsView";

const TEAM_VIEWS = [
	"features",
	"forecasts",
	"metrics",
	"refinement",
	"reports",
	"settings",
	"access",
] as const;

type TeamViewType = (typeof TEAM_VIEWS)[number];

const initialViewFor = (tabParam: string | undefined): TeamViewType =>
	TEAM_VIEWS.find((view) => view === tabParam) ?? "features";

// A tab that is switched off for this Team cannot be the open one, even when the address names it.
const isViewUnavailable = (team: Team, view: TeamViewType): boolean =>
	(view === "features" && team.features.length === 0) ||
	(view === "refinement" && !team.refinementConfigured);

// Only somebody who can open Settings is sent there; a reader has no Settings tab to go to.
const refinementTabTooltip = (
	team: Team,
	canChooseStates: boolean,
	teamTerm: string,
	refinementTerm: string,
): string => {
	if (team.refinementConfigured) {
		return "";
	}

	return canChooseStates
		? `Choose ${refinementTerm.toLowerCase()} states in Settings → ${refinementTerm}`
		: `A ${teamTerm} admin needs to choose ${refinementTerm.toLowerCase()} states first`;
};

const LeafUnitDetail: React.FC = () => {
	const navigate = useNavigate();
	const { unit, tab, reportId } = useParams<{
		unit: string;
		tab?: string;
		reportId?: string;
	}>();
	const leafUnitId = Number(unit);
	const refreshFeatureList = useRefreshFeatureList({
		kind: "team",
		id: leafUnitId,
	});

	const { getTerm } = useTerminology();
	const teamTerm = getTerm(TERMINOLOGY_KEYS.TEAM);
	const featuresTerm = getTerm(TERMINOLOGY_KEYS.FEATURES);
	const portfolioTerm = getTerm(TERMINOLOGY_KEYS.PORTFOLIO);
	const refinementTerm = getTerm(TERMINOLOGY_KEYS.REFINEMENT);

	const { canUpdateTeamData, maxTeamsWithoutPremium } =
		useLicenseRestrictions();

	const [team, setTeam] = useState<Team>();
	const [hasNoAccess, setHasNoAccess] = useState(false);
	const [isLoading, setIsLoading] = useState<boolean>(true);
	const [isTeamUpdating, setIsTeamUpdating] = useState<boolean>(false);
	const [lastTeamRefreshFailed, setLastTeamRefreshFailed] =
		useState<boolean>(false);
	const [activeView, setActiveView] = useState<TeamViewType>(
		initialViewFor(tab),
	);
	const [pendingTeamRefresh, setPendingTeamRefresh] = useState(false);
	const access = useScopedAccess("Team", team?.id);
	const { loadMembers, createGroupMapping, removeGroupMapping } = access;

	// Always reflect the latest activeView inside async subscription callbacks
	const activeViewRef = useRef(activeView);
	activeViewRef.current = activeView;

	const {
		teamService,
		unitService,
		updateSubscriptionService,
		workTrackingSystemService,
	} = useContext(ApiServiceContext);
	const unitListsChanged = useUnitListsChanged();
	const reportUsage = useUsageDataReporter();
	useFeaturesHeldForUsageData(
		"Team",
		leafUnitId,
		isLoading,
		team && { id: team.id, featuresCount: team.features.length },
	);
	const { settingsLoaded, settingsSaved } = useRefinementSetUpReporter();

	const rbac = useRbac();

	const showSettingsTab = !team || rbac.isTeamAdmin(team.id);
	const showAccessTab =
		!!team && rbac.isRbacEnabled && rbac.isTeamAdmin(team.id);
	const showWriteControls = !team || rbac.isTeamAdmin(team.id);

	const fetchTeam = useCallback(async () => {
		setHasNoAccess(false);

		const leafUnitData = await unitService
			.getUnit(TEAM_LEVEL, leafUnitId)
			.catch(() => undefined);

		setTeam(leafUnitData ?? undefined);
		setHasNoAccess(!leafUnitData);
		setIsLoading(false);

		return leafUnitData;
	}, [unitService, leafUnitId]);

	const updateTeamSettings = useCallback(
		async (
			updateFn: (settings: ITeamSettings) => void,
			shouldUpdatePortfolioForecasts = false,
		) => {
			if (!team) return;

			const settings = await unitService.getUnitSettings(TEAM_LEVEL, team.id);
			updateFn(settings);
			await unitService.saveUnit(TEAM_LEVEL, settings);
			await unitListsChanged();
			await fetchTeam();

			if (shouldUpdatePortfolioForecasts) {
				await teamService.updateForecastsForTeamPortfolios(team.id);
			}
		},
		[team, teamService, unitService, fetchTeam, unitListsChanged],
	);

	// The save already went through, so a failed read here keeps the Team on screen rather than
	// saying it can no longer be reached.
	const rereadTeamAfterSave = useCallback(async () => {
		const leafUnitData = await unitService
			.getUnit(TEAM_LEVEL, leafUnitId)
			.catch(() => undefined);
		if (leafUnitData) {
			setTeam(leafUnitData);
		}
	}, [unitService, leafUnitId]);

	// The settings form saves without leaving Settings, so the Team is read again right after an
	// accepted save: anything the saved settings switch on, such as the Refinement tab, shows at once.
	const saveTeamSettings = useCallback(
		async (settings: ITeamSettings) => {
			const savedSettings = await unitService.saveUnit(TEAM_LEVEL, settings);
			await unitListsChanged();
			settingsSaved(savedSettings);
			await rereadTeamAfterSave();
			return savedSettings;
		},
		[unitService, rereadTeamAfterSave, settingsSaved, unitListsChanged],
	);

	const onUpdateTeamData = async () => {
		if (!team) {
			return;
		}

		setIsTeamUpdating(true);
		reportUsage({ name: UsageDataEventName.TeamRefreshTriggered });
		await unitService.refreshUnit(TEAM_LEVEL, team.id).catch((error) => {
			console.error("Error requesting a team data update:", error);
		});
	};

	const fetchTeamRef = useRef(fetchTeam);
	fetchTeamRef.current = fetchTeam;

	useEffect(() => {
		fetchTeam().catch((error) => {
			console.error("Error fetching team:", error);
		});
	}, [fetchTeam]);

	useEffect(() => {
		const handleTeamUpdate = async (update: IUpdateStatus) => {
			if (update.status === "Completed") {
				// The Features list is a keyed read of its own, so it asks again once the owner has updated.
				refreshFeatureList();
				setIsTeamUpdating(false);
				setLastTeamRefreshFailed(false);
				if (activeViewRef.current === "settings") {
					setPendingTeamRefresh(true);
				} else {
					await fetchTeamRef.current();
				}
			} else {
				updateTeamRefreshButton(update);
			}
		};

		const updateTeamRefreshButton = (update: IUpdateStatus | null) => {
			if (update) {
				const isUpdating =
					update.status === "Queued" || update.status === "InProgress";
				setIsTeamUpdating(isUpdating);
				setLastTeamRefreshFailed(update.status === "Failed");
			}
		};

		const setUpTeamSubscription = async () => {
			await updateSubscriptionService.subscribeToTeamUpdates(
				leafUnitId,
				handleTeamUpdate,
			);

			const updateStatus = await updateSubscriptionService.getUpdateStatus(
				"Team",
				leafUnitId,
			);
			updateTeamRefreshButton(updateStatus);
		};

		setUpTeamSubscription().catch((error) => {
			console.error("Error subscribing to team updates:", error);
		});

		return () => {
			updateSubscriptionService
				.unsubscribeFromTeamUpdates(leafUnitId)
				.catch((error) => {
					console.error("Error cleaning up team subscription:", error);
				});
		};
	}, [leafUnitId, updateSubscriptionService, refreshFeatureList]);

	const portfolioSubscriptionKey = team?.portfolios
		?.map((portfolio) => portfolio.id)
		.sort((a, b) => a - b)
		.join(",");

	useEffect(() => {
		if (!portfolioSubscriptionKey) return;

		const portfolioIds = portfolioSubscriptionKey.split(",").map(Number);

		const handleForecastUpdate = async (update: IUpdateStatus) => {
			if (update.status !== "Completed") {
				return;
			}

			refreshFeatureList();
			if (activeViewRef.current !== "settings") {
				await fetchTeamRef.current();
			}
		};

		const subscribeAll = async () => {
			await Promise.all(
				portfolioIds.map((portfolioId) =>
					updateSubscriptionService.subscribeToForecastUpdates(
						portfolioId,
						handleForecastUpdate,
					),
				),
			);
		};

		subscribeAll().catch((error) => {
			console.error("Error subscribing to forecast updates:", error);
		});

		return () => {
			for (const portfolioId of portfolioIds) {
				updateSubscriptionService
					.unsubscribeFromForecastUpdates(portfolioId)
					.catch((error) => {
						console.error("Error cleaning up forecast subscription:", error);
					});
			}
		};
	}, [portfolioSubscriptionKey, updateSubscriptionService, refreshFeatureList]);

	useEffect(() => {
		if (team && isViewUnavailable(team, activeView)) {
			const newView = "forecasts";
			setActiveView(newView);
			reportFailedNavigation(
				navigate(unitAddress(TEAM_LEVEL, leafUnitId, newView), {
					replace: true,
				}),
			);
		}
	}, [team, activeView, leafUnitId, navigate]);

	// Flush any pending background refresh as soon as the user leaves the settings tab
	useEffect(() => {
		if (pendingTeamRefresh && activeView !== "settings") {
			setPendingTeamRefresh(false);
			fireAndForget(fetchTeam());
		}
	}, [activeView, pendingTeamRefresh, fetchTeam]);

	useEffect(() => {
		if (activeView === "access" && team) {
			fireAndForget(loadMembers());
		}
	}, [activeView, team, loadMembers]);

	const handleViewChange = (
		_event: React.SyntheticEvent,
		newView: TeamViewType,
	) => {
		setActiveView(newView);
		reportFailedNavigation(
			navigate(unitAddress(TEAM_LEVEL, leafUnitId, newView), { replace: true }),
		);
	};

	return (
		<SnackbarErrorHandler>
			<LoadingAnimation hasError={false} isLoading={isLoading}>
				<Container maxWidth={false}>
					{hasNoAccess && (
						<Alert
							severity="info"
							sx={{ mb: 2 }}
							data-testid="team-no-access-alert"
						>
							This team is unavailable or you no longer have access. Contact a
							System Admin if you need access restored.
						</Alert>
					)}

					{team && (
						<Grid container spacing={3}>
							<Grid size={{ xs: 12 }}>
								<DetailHeader
									leftContent={
										<Stack spacing={1} direction="row">
											<FeatureOwnerHeader featureOwner={team} />
										</Stack>
									}
									quickSettingsContent={
										showWriteControls ? (
											<QuickSettingsBar>
												<ThroughputQuickSetting
													useFixedDates={team.useFixedDatesForThroughput}
													startDate={team.throughputStartDate}
													endDate={team.throughputEndDate}
													hasBlackoutOverlap={team.hasThroughputBlackoutOverlap}
													hasForecastFilter={team.hasForecastFilter}
													onSave={async (
														useFixedDates,
														throughputHistory,
														startDate,
														endDate,
													) => {
														await updateTeamSettings((settings) => {
															settings.useFixedDatesForThroughput =
																useFixedDates;
															settings.throughputHistory = throughputHistory;
															if (startDate) {
																settings.throughputHistoryStartDate = startDate;
															}
															if (endDate) {
																settings.throughputHistoryEndDate = endDate;
															}
														}, true);
													}}
													disabled={!canUpdateTeamData}
												/>
												<SleQuickSetting
													probability={team.serviceLevelExpectationProbability}
													range={team.serviceLevelExpectationRange}
													onSave={async (probability, range) => {
														await updateTeamSettings((settings) => {
															settings.serviceLevelExpectationProbability =
																probability;
															settings.serviceLevelExpectationRange = range;
														});
													}}
													disabled={!canUpdateTeamData}
												/>
												<SystemWipQuickSetting
													wipLimit={team.systemWIPLimit}
													onSave={async (systemWip) => {
														await updateTeamSettings((settings) => {
															settings.systemWIPLimit = systemWip;
														});
													}}
													disabled={!canUpdateTeamData}
												/>
												<FeatureWipQuickSetting
													featureWip={team.featureWip}
													onSave={async (featureWip) => {
														await updateTeamSettings((settings) => {
															settings.featureWIP = featureWip;
														}, true);
													}}
													disabled={!canUpdateTeamData}
												/>
											</QuickSettingsBar>
										) : undefined
									}
									centerContent={
										<Tabs
											value={activeView}
											onChange={handleViewChange}
											aria-label="team view tabs"
										>
											<Tab
												label={
													<Tooltip
														title={
															team.features.length === 0
																? `Add ${teamTerm} to a ${portfolioTerm} to see all ${featuresTerm} associated with the ${teamTerm}.`
																: ""
														}
														arrow
													>
														<span style={{ pointerEvents: "auto" }}>
															{featuresTerm}
														</span>
													</Tooltip>
												}
												value="features"
												disabled={team.features.length === 0}
												aria-label={featuresTerm}
											/>
											<Tab label="Forecasts" value="forecasts" />
											<Tab label="Metrics" value="metrics" />
											<Tab
												label={
													<Tooltip
														title={refinementTabTooltip(
															team,
															showSettingsTab,
															teamTerm,
															refinementTerm,
														)}
														arrow
													>
														<span style={{ pointerEvents: "auto" }}>
															{refinementTerm}
														</span>
													</Tooltip>
												}
												value="refinement"
												disabled={!team.refinementConfigured}
												aria-label={refinementTerm}
											/>
											<Tab label="Reports" value="reports" />
											{showSettingsTab && (
												<Tab label="Settings" value="settings" />
											)}
											{showAccessTab && <Tab label="Access" value="access" />}
										</Tabs>
									}
									rightContent={
										showWriteControls ? (
											<LicenseTooltip
												canUseFeature={canUpdateTeamData}
												defaultTooltip={`Update ${teamTerm} Data`}
												premiumExtraInfo={`Free users can only update team data for up to ${maxTeamsWithoutPremium} teams.`}
											>
												<span>
													<IconButton
														aria-label={`Update ${teamTerm} Data`}
														onClick={onUpdateTeamData}
														disabled={!canUpdateTeamData || isTeamUpdating}
														color="primary"
													>
														<RefreshStatusIcon
															isUpdating={isTeamUpdating}
															hasFailed={lastTeamRefreshFailed}
															failedLabel={`Last ${teamTerm} refresh failed`}
														/>
													</IconButton>
												</span>
											</LicenseTooltip>
										) : undefined
									}
								/>
							</Grid>

							<Grid size={{ xs: 12 }}>
								{activeView === "features" && team && (
									<LeafUnitFeaturesView leafUnit={team} />
								)}

								{activeView === "forecasts" && team && (
									<TeamForecastView team={team} />
								)}

								{activeView === "metrics" && team && (
									<TeamMetricsView team={team} />
								)}

								{activeView === "refinement" && team.refinementConfigured && (
									<RefinementView team={team} />
								)}

								{activeView === "reports" &&
									(reportId ? (
										<ReportView
											owner={{ kind: "team", id: team.id }}
											reportId={Number(reportId)}
										/>
									) : (
										<ReportsTab
											owner={{ kind: "team", id: team.id }}
											ownerName={team.name}
										/>
									))}

								{activeView === "settings" && team && (
									<ModifyTeamSettings
										title={`Edit ${teamTerm}`}
										getWorkTrackingSystems={() =>
											workTrackingSystemService.getConnectionSummaries()
										}
										getTeamSettings={() =>
											unitService
												.getUnitSettings(TEAM_LEVEL, team.id)
												.then(settingsLoaded)
										}
										saveTeamSettings={saveTeamSettings}
										validateTeamSettings={(settings) =>
											teamService.validateTeamSettings(settings)
										}
										disableSave={!canUpdateTeamData}
									/>
								)}

								{activeView === "access" && team && (
									<Stack spacing={2}>
										<ScopedMembershipManager
											title="Team Access"
											members={access.members}
											allowedRoles={["TeamAdmin", "Viewer"]}
											loading={access.membersLoading}
											error={access.membersError}
											onAssignRole={access.assignRole}
											onRemoveRole={access.removeMember}
										/>
										<SystemWideRulesNotice unitKind="Team" unitId={team.id} />
										<ScopedGroupMappingManager
											title="Team Group Access"
											allowedRoles={["TeamAdmin", "Viewer"]}
											groupMappingsFetcher={access.loadGroupMappings}
											onCreateMapping={createGroupMapping}
											onRemoveMapping={removeGroupMapping}
											readOnly={
												!rbac.isSystemAdmin || rbac.isLoading || rbac.loadFailed
											}
										/>
									</Stack>
								)}
							</Grid>
						</Grid>
					)}
				</Container>
			</LoadingAnimation>
		</SnackbarErrorHandler>
	);
};

export default LeafUnitDetail;
