import { Container, IconButton, Stack, Tab, Tabs } from "@mui/material";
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
import ModifyUpperUnitSettings from "../../../components/Common/ProjectSettings/ModifyUpperUnitSettings";
import PortfolioFeatureWipQuickSetting from "../../../components/Common/QuickSettings/PortfolioFeatureWipQuickSetting";
import SleQuickSetting from "../../../components/Common/QuickSettings/SleQuickSetting";
import SystemWipQuickSetting from "../../../components/Common/QuickSettings/SystemWipQuickSetting";
import QuickSettingsBar from "../../../components/Common/QuickSettingsBar/QuickSettingsBar";
import RefreshStatusIcon from "../../../components/Common/RefreshStatusIcon/RefreshStatusIcon";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { useRefreshFeatureList } from "../../../hooks/useFeatureList";
import { useLevelWords } from "../../../hooks/useLevelWords";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useRbac } from "../../../hooks/useRbac";
import { useScopedAccess } from "../../../hooks/useScopedAccess";
import {
	useTeamsLoader,
	useUnitListsChanged,
} from "../../../hooks/useUnitLists";
import {
	TEAM_LEVEL,
	type UpperUnitLevel,
} from "../../../models/Mapping/UnitLevel";
import type {
	IUpperUnit,
	Portfolio,
} from "../../../models/Portfolio/Portfolio";
import type { IPortfolioSettings } from "../../../models/Portfolio/PortfolioSettings";
import type { ITeamSettings } from "../../../models/Team/TeamSettings";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import {
	unitAddress,
	upperLevelOfAddress,
} from "../../../models/Units/unitAddress";
import { ApiError } from "../../../services/Api/ApiError";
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
import PortfolioDeliveryView from "./PortfolioDeliveryView";
import PortfolioMetricsView from "./PortfolioMetricsView";
import UpperUnitForecastView from "./UpperUnitForecastView";
import UpperUnitUnavailable from "./UpperUnitUnavailable";

const PORTFOLIO_VIEWS = [
	"features",
	"deliveries",
	"metrics",
	"reports",
	"settings",
	"access",
] as const;

type PortfolioViewType = (typeof PORTFOLIO_VIEWS)[number];

const initialViewFor = (tabParam: string | undefined): PortfolioViewType =>
	PORTFOLIO_VIEWS.find((view) => view === tabParam) ?? "features";

/** A refused right or a unit that is gone reads as unavailable; any other failed read as could not be loaded. */
const isRefusedOrGone = (error: unknown): boolean =>
	error instanceof ApiError && (error.code === 403 || error.code === 404);

const UpperUnitOnItsLevel: React.FC<{ readonly unitLevel: UpperUnitLevel }> = ({
	unitLevel,
}) => {
	const navigate = useNavigate();
	const { unit, tab, reportId } = useParams<{
		unit: string;
		tab?: string;
		reportId?: string;
	}>();
	const upperUnitId = Number(unit);
	const refreshFeatureList = useRefreshFeatureList({
		kind: "upper",
		level: unitLevel,
		id: upperUnitId,
	});

	const [portfolio, setPortfolio] = useState<Portfolio>();
	const [hasNoAccess, setHasNoAccess] = useState(false);
	const [couldNotLoad, setCouldNotLoad] = useState(false);

	const [isLoading, setIsLoading] = useState<boolean>(true);
	const [isPortfolioUpdating, setIsPortfolioUpdating] =
		useState<boolean>(false);
	const [lastPortfolioRefreshFailed, setLastPortfolioRefreshFailed] =
		useState<boolean>(false);

	const [activeView, setActiveView] = useState<PortfolioViewType>(
		initialViewFor(tab),
	);
	const [pendingPortfolioRefresh, setPendingPortfolioRefresh] = useState(false);
	const access = useScopedAccess("Portfolio", portfolio?.id);
	const { loadMembers, createGroupMapping, removeGroupMapping } = access;

	// Always reflect the latest activeView inside async subscription callbacks
	const activeViewRef = useRef(activeView);
	activeViewRef.current = activeView;

	const [involvedTeams, setInvolvedTeams] = useState<ITeamSettings[]>([]);

	const {
		portfolioService,
		unitService,
		updateSubscriptionService,
		workTrackingSystemService,
	} = useContext(ApiServiceContext);
	const unitListsChanged = useUnitListsChanged();
	const getAllTeams = useTeamsLoader();
	const reportUsage = useUsageDataReporter();
	useFeaturesHeldForUsageData(
		"Portfolio",
		upperUnitId,
		isLoading,
		portfolio && {
			id: portfolio.id,
			featuresCount: portfolio.features.length,
		},
	);

	const rbac = useRbac();

	const showSettingsTab = !portfolio || rbac.isPortfolioAdmin(portfolio.id);
	const showAccessTab =
		!!portfolio && rbac.isRbacEnabled && rbac.isPortfolioAdmin(portfolio.id);
	const showWriteControls = !portfolio || rbac.isPortfolioAdmin(portfolio.id);
	const canEditDeliveries = !portfolio || rbac.isPortfolioAdmin(portfolio.id);

	const { getTerm } = useTerminology();
	const { unitSingular } = useLevelWords()(unitLevel);
	const featuresTerm = getTerm(TERMINOLOGY_KEYS.FEATURES);
	const deliveriesTerm = getTerm(TERMINOLOGY_KEYS.DELIVERIES);
	const { canUpdatePortfolioData, maxPortfoliosWithoutPremium } =
		useLicenseRestrictions();

	const fetchPortfolio = useCallback(async () => {
		const fetchInvolvedTeams = (
			upperUnitData: IUpperUnit | null,
		): Promise<ITeamSettings[]> =>
			Promise.all(
				(upperUnitData?.involvedTeams ?? []).map((involvedTeam) =>
					unitService.getUnitSettings(TEAM_LEVEL, involvedTeam.id),
				),
			);

		setHasNoAccess(false);
		setCouldNotLoad(false);

		try {
			const upperUnitData = await unitService.getUnit(unitLevel, upperUnitId);
			if (upperUnitData) {
				const settings = await unitService.getUnitSettings(
					unitLevel,
					upperUnitId,
				);
				const involvedTeamData = await fetchInvolvedTeams(upperUnitData);

				if (settings) {
					setPortfolio(upperUnitData);
					setInvolvedTeams(involvedTeamData);
				}
			} else {
				setPortfolio(undefined);
				setInvolvedTeams([]);
				setHasNoAccess(true);
			}
		} catch (error) {
			setPortfolio(undefined);
			setInvolvedTeams([]);
			if (isRefusedOrGone(error)) {
				setHasNoAccess(true);
			} else {
				setCouldNotLoad(true);
			}
		}

		setIsLoading(false);
	}, [unitService, unitLevel, upperUnitId]);

	const updatePortfolioSettings = useCallback(
		async (updateFn: (settings: IPortfolioSettings) => void) => {
			if (!portfolio) return;

			const settings = await unitService.getUnitSettings(
				unitLevel,
				portfolio.id,
			);
			updateFn(settings);
			await unitService.saveUnit(unitLevel, settings);
			await unitListsChanged();
			await fetchPortfolio();
		},
		[portfolio, unitService, unitLevel, fetchPortfolio, unitListsChanged],
	);

	const updateTeamSettingsFromPortfolio = useCallback(
		async (
			teamId: number,
			updateFn: (settings: ITeamSettings) => void,
			shouldRefreshForecasts = false,
		) => {
			if (!portfolio) return;

			const settings = await unitService.getUnitSettings(TEAM_LEVEL, teamId);
			updateFn(settings);
			await unitService.saveUnit(TEAM_LEVEL, settings);
			await unitListsChanged();
			await fetchPortfolio();

			if (shouldRefreshForecasts) {
				await portfolioService.refreshForecastsForPortfolio(portfolio.id);
			}
		},
		[
			portfolio,
			unitService,
			portfolioService,
			fetchPortfolio,
			unitListsChanged,
		],
	);

	const onRefreshFeatures = async () => {
		if (portfolio == null) {
			return;
		}

		setIsPortfolioUpdating(true);
		reportUsage({ name: UsageDataEventName.PortfolioRefreshTriggered });
		await unitService.refreshUnit(unitLevel, portfolio.id);
	};

	const handleViewChange = (
		_event: React.SyntheticEvent,
		newView: PortfolioViewType,
	) => {
		setActiveView(newView);
		reportFailedNavigation(
			navigate(unitAddress(unitLevel, upperUnitId, newView), {
				replace: true,
			}),
		);
	};

	const fetchPortfolioRef = useRef(fetchPortfolio);
	fetchPortfolioRef.current = fetchPortfolio;

	useEffect(() => {
		fetchPortfolio().catch((error) => {
			console.error("Error fetching portfolio:", error);
		});
	}, [fetchPortfolio]);

	useEffect(() => {
		const handlePortfolioUpdate = async (update: IUpdateStatus) => {
			if (update.status === "Completed") {
				// The Features list is a keyed read of its own, so it asks again once the owner has updated.
				refreshFeatureList();
				if (activeViewRef.current === "settings") {
					setPendingPortfolioRefresh(true);
				} else {
					await fetchPortfolioRef.current();
				}
			}

			updatePortfolioRefreshButton(update);
		};

		const updatePortfolioRefreshButton = (update: IUpdateStatus | null) => {
			const isFeatureUpdate =
				update?.updateType === "Features" || update?.updateType === "Forecasts";

			if (!isFeatureUpdate) {
				return;
			}

			const isUpdating =
				update?.status === "Queued" || update?.status === "InProgress";
			setIsPortfolioUpdating(isUpdating);

			// Only what this button actually refreshes. Forecasts run on their own schedule and are
			// triggered by a refresh that has just finished, so letting one report on this flag means a
			// forecast completing quietly clears the mark left by the refresh that failed - and the icon
			// goes back to healthy over data that was never updated.
			if (update?.updateType === "Features") {
				setLastPortfolioRefreshFailed(update.status === "Failed");
			}
		};

		const setUpSubscriptions = async () => {
			await updateSubscriptionService.subscribeToFeatureUpdates(
				upperUnitId,
				handlePortfolioUpdate,
			);
			await updateSubscriptionService.subscribeToForecastUpdates(
				upperUnitId,
				handlePortfolioUpdate,
			);

			const portfolioUpdateStatus =
				await updateSubscriptionService.getUpdateStatus(
					"Features",
					upperUnitId,
				);
			updatePortfolioRefreshButton(portfolioUpdateStatus);

			const forecastUpdateStatus =
				await updateSubscriptionService.getUpdateStatus(
					"Forecasts",
					upperUnitId,
				);
			updatePortfolioRefreshButton(forecastUpdateStatus);
		};

		setUpSubscriptions().catch((error) => {
			console.error("Error subscribing to portfolio updates:", error);
		});

		return () => {
			updateSubscriptionService
				.unsubscribeFromFeatureUpdates(upperUnitId)
				.catch((error) => {
					console.error(
						"Error cleaning up portfolio feature subscription:",
						error,
					);
				});
			updateSubscriptionService
				.unsubscribeFromForecastUpdates(upperUnitId)
				.catch((error) => {
					console.error(
						"Error cleaning up portfolio forecast subscription:",
						error,
					);
				});
		};
	}, [upperUnitId, updateSubscriptionService, refreshFeatureList]);

	// Flush any pending background refresh as soon as the user leaves the settings tab
	useEffect(() => {
		if (pendingPortfolioRefresh && activeView !== "settings") {
			setPendingPortfolioRefresh(false);
			fireAndForget(fetchPortfolio());
		}
	}, [activeView, pendingPortfolioRefresh, fetchPortfolio]);

	useEffect(() => {
		if (activeView === "access" && portfolio) {
			fireAndForget(loadMembers());
		}
	}, [activeView, portfolio, loadMembers]);

	return (
		<SnackbarErrorHandler>
			<LoadingAnimation hasError={false} isLoading={isLoading}>
				<Container maxWidth={false}>
					{hasNoAccess && <UpperUnitUnavailable />}

					<LoadingAnimation isLoading={false} hasError={couldNotLoad}>
						{null}
					</LoadingAnimation>

					{portfolio && (
						<Grid container spacing={3}>
							<Grid size={{ xs: 12 }}>
								<DetailHeader
									leftContent={
										<Stack spacing={1} direction="row">
											<FeatureOwnerHeader featureOwner={portfolio} />
										</Stack>
									}
									quickSettingsContent={
										showWriteControls ? (
											<QuickSettingsBar>
												<SleQuickSetting
													probability={
														portfolio.serviceLevelExpectationProbability
													}
													range={portfolio.serviceLevelExpectationRange}
													onSave={async (probability, range) => {
														await updatePortfolioSettings((settings) => {
															settings.serviceLevelExpectationProbability =
																probability;
															settings.serviceLevelExpectationRange = range;
														});
													}}
													disabled={!canUpdatePortfolioData}
												/>
												<SystemWipQuickSetting
													wipLimit={portfolio.systemWIPLimit}
													onSave={async (systemWip) => {
														await updatePortfolioSettings((settings) => {
															settings.systemWIPLimit = systemWip;
														});
													}}
													disabled={!canUpdatePortfolioData}
												/>
												<PortfolioFeatureWipQuickSetting
													teams={involvedTeams}
													onSave={async (teamId, featureWip) => {
														await updateTeamSettingsFromPortfolio(
															teamId,
															(settings) => {
																settings.featureWIP = featureWip;
															},
															true,
														);
													}}
													disabled={!canUpdatePortfolioData}
												/>
											</QuickSettingsBar>
										) : undefined
									}
									centerContent={
										<Tabs
											value={activeView}
											onChange={handleViewChange}
											aria-label="portfolio view tabs"
										>
											<Tab label={featuresTerm} value="features" />
											<Tab label={deliveriesTerm} value="deliveries" />
											<Tab label="Metrics" value="metrics" />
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
												canUseFeature={canUpdatePortfolioData}
												defaultTooltip={`Refresh ${featuresTerm}`}
												premiumExtraInfo={`Free users can only update portfolio data for up to ${maxPortfoliosWithoutPremium} portfolio.`}
											>
												<span>
													<IconButton
														aria-label={`Refresh ${featuresTerm}`}
														onClick={onRefreshFeatures}
														disabled={
															!canUpdatePortfolioData || isPortfolioUpdating
														}
														color="primary"
													>
														<RefreshStatusIcon
															isUpdating={isPortfolioUpdating}
															hasFailed={lastPortfolioRefreshFailed}
															failedLabel={`Last ${featuresTerm} refresh failed`}
														/>
													</IconButton>
												</span>
											</LicenseTooltip>
										) : undefined
									}
								/>
							</Grid>

							<Grid size={{ xs: 12 }}>
								{activeView === "features" && portfolio && (
									<UpperUnitForecastView
										upperUnit={portfolio}
										unitLevel={unitLevel}
									/>
								)}

								{activeView === "deliveries" && portfolio && (
									<PortfolioDeliveryView
										portfolio={portfolio}
										canEdit={canEditDeliveries}
									/>
								)}

								{activeView === "metrics" && portfolio && (
									<PortfolioMetricsView
										portfolio={portfolio}
										level={unitLevel}
									/>
								)}

								{activeView === "reports" &&
									(reportId ? (
										<ReportView
											owner={{ kind: "portfolio", id: portfolio.id }}
											reportId={Number(reportId)}
										/>
									) : (
										<ReportsTab
											owner={{ kind: "portfolio", id: portfolio.id }}
											ownerName={portfolio.name}
										/>
									))}

								{activeView === "settings" && portfolio && (
									<ModifyUpperUnitSettings
										level={unitLevel}
										title={`Edit ${unitSingular}`}
										getWorkTrackingSystems={() =>
											workTrackingSystemService.getConnectionSummaries()
										}
										getProjectSettings={() =>
											unitService.getUnitSettings(unitLevel, portfolio.id)
										}
										getAllTeams={getAllTeams}
										saveProjectSettings={async (settings) => {
											const saved = await unitService.saveUnit(
												unitLevel,
												settings,
											);
											await unitListsChanged();
											return saved;
										}}
										validateProjectSettings={(settings) =>
											unitService.validateUnit(unitLevel, settings)
										}
									/>
								)}

								{activeView === "access" && portfolio && (
									<Stack spacing={2}>
										<ScopedMembershipManager
											title={`${unitSingular} Access`}
											members={access.members}
											allowedRoles={["PortfolioAdmin", "Viewer"]}
											loading={access.membersLoading}
											error={access.membersError}
											onAssignRole={access.assignRole}
											onRemoveRole={access.removeMember}
										/>
										<SystemWideRulesNotice
											unitKind="Portfolio"
											unitId={portfolio.id}
										/>
										<ScopedGroupMappingManager
											title={`${unitSingular} Group Access`}
											allowedRoles={["PortfolioAdmin", "Viewer"]}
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

/** An address that names no level above the Teams finds no upper unit, and is shown as one that is not there. */
const UpperUnitDetail: React.FC = () => {
	const { level } = useParams<{ level?: string }>();
	const unitLevel = upperLevelOfAddress(level);
	if (unitLevel === undefined) {
		return (
			<Container maxWidth={false}>
				<UpperUnitUnavailable />
			</Container>
		);
	}

	return <UpperUnitOnItsLevel unitLevel={unitLevel} />;
};

export default UpperUnitDetail;
