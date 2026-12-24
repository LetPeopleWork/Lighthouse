import { type Mocked, vi } from "vitest";
import type { IApiKeyService } from "../services/Api/ApiKeyService";
import type { IApiServiceContext } from "../services/Api/ApiServiceContext";
import type { IBlackoutPeriodService } from "../services/Api/BlackoutPeriodService";
import type { IConnectionHealthService } from "../services/Api/ConnectionHealthService";
import type { IConnectionMappingService } from "../services/Api/ConnectionMappingService";
import type { IDeliveryService } from "../services/Api/DeliveryService";
import type { IEncryptionService } from "../services/Api/EncryptionService";
import type { IFeatureService } from "../services/Api/FeatureService";
import type { ILevelService } from "../services/Api/LevelService";
import type { ILicensingService } from "../services/Api/LicensingService";
import type { ILogService } from "../services/Api/LogService";
import type {
	IProjectMetricsService,
	ITeamMetricsService,
} from "../services/Api/MetricsService";
import type { IOAuthService } from "../services/Api/OAuthService";
import type { IOptionalFeatureService } from "../services/Api/OptionalFeatureService";
import type { IPortfolioService } from "../services/Api/PortfolioService";
import type { IRbacService } from "../services/Api/RbacService";
import type { IRecurringBlackoutRuleService } from "../services/Api/RecurringBlackoutRuleService";
import type { ISettingsService } from "../services/Api/SettingsService";
import type { ISuggestionService } from "../services/Api/SuggestionService";
import type { ISurveyNudgeService } from "../services/Api/SurveyNudgeService";
import type { ISystemInfoService } from "../services/Api/SystemInfoService";
import type { ITeamService } from "../services/Api/TeamService";
import type { ITerminologyService } from "../services/Api/TerminologyService";
import type { IUnitService } from "../services/Api/UnitService";
import type { IUsageDataService } from "../services/Api/UsageDataService";
import type { IVersionService } from "../services/Api/VersionService";
import type { IWorkTrackingSystemService } from "../services/Api/WorkTrackingSystemService";
import type { IUpdateSubscriptionService } from "../services/UpdateSubscriptionService";

type MockApiServiceOverrides = Partial<
	Omit<IApiServiceContext, "levelService" | "connectionMappingService">
> & {
	levelService?: Partial<ILevelService>;
	connectionMappingService?: Partial<IConnectionMappingService>;
};

/**
 * A unit service that answers from the team and portfolio mocks a test already set up, read when
 * called, so a test that swaps one of those mocks still steers what the unit page reads.
 */
/** What a test that set up no stub for a read gets: an answer that never comes, as a service that never replies. */
const unanswered = () => new Promise<never>(() => {});

const unitServiceOverTheOldOnes = (
	overrides: MockApiServiceOverrides,
): IUnitService => {
	const atLevel = <T, U>(
		level: number,
		leaf: () => T,
		upper: () => U,
	): T | U => (level === 1 ? leaf() : upper());
	return {
		listUnits: ((level: number) =>
			atLevel(
				level,
				() => overrides.teamService?.getTeams(),
				() => overrides.portfolioService?.getPortfolios(),
			) ?? unanswered()) as IUnitService["listUnits"],
		createUnit: ((level: number, settings: never) =>
			atLevel(
				level,
				() => overrides.teamService?.createTeam(settings),
				() => overrides.portfolioService?.createPortfolio(settings),
			) ?? unanswered()) as IUnitService["createUnit"],
		getUnit: ((level: number, unit: number) =>
			atLevel(
				level,
				() => overrides.teamService?.getTeam(unit),
				() => overrides.portfolioService?.getPortfolio(unit),
			) ?? unanswered()) as IUnitService["getUnit"],
		getUnitSettings: ((level: number, unit: number) =>
			atLevel(
				level,
				() => overrides.teamService?.getTeamSettings(unit),
				() => overrides.portfolioService?.getPortfolioSettings(unit),
			) ?? unanswered()) as IUnitService["getUnitSettings"],
		validateUnit: vi.fn(),
		saveUnit: vi.fn(),
		getUnitSize: vi.fn(),
		refreshUnit: vi.fn().mockResolvedValue(undefined),
		deleteUnit: vi.fn().mockResolvedValue(undefined),
	};
};

export const createMockApiServiceContext = (
	overrides: MockApiServiceOverrides,
): IApiServiceContext => {
	return {
		authService: null as unknown as IApiServiceContext["authService"],
		apiKeyService: null as unknown as IApiServiceContext["apiKeyService"],
		forecastService: null as unknown as IApiServiceContext["forecastService"],
		// A real one rather than the null the rest of this default context still holds: the header's
		// popover reads recent problems on every render, and a null here made that read throw, which
		// left the section absent from every test that did not ask for it by name. A section nothing
		// renders is a section nothing covers.
		logService: createMockLogService(),
		portfolioService: null as unknown as IApiServiceContext["portfolioService"],
		settingsService: null as unknown as IApiServiceContext["settingsService"],
		teamService: null as unknown as IApiServiceContext["teamService"],
		unitService: unitServiceOverTheOldOnes(overrides),
		teamMetricsService:
			null as unknown as IApiServiceContext["teamMetricsService"],
		versionService: null as unknown as IApiServiceContext["versionService"],
		workTrackingSystemService:
			null as unknown as IApiServiceContext["workTrackingSystemService"],
		optionalFeatureService:
			null as unknown as IApiServiceContext["optionalFeatureService"],
		updateSubscriptionService:
			null as unknown as IApiServiceContext["updateSubscriptionService"],
		portfolioMetricsService:
			null as unknown as IApiServiceContext["portfolioMetricsService"],
		suggestionService:
			null as unknown as IApiServiceContext["suggestionService"],
		featureService: null as unknown as IApiServiceContext["featureService"],
		terminologyService:
			null as unknown as IApiServiceContext["terminologyService"],
		licensingService: null as unknown as IApiServiceContext["licensingService"],
		rbacService: createMockRbacService(),
		demoDataService: null as unknown as IApiServiceContext["demoDataService"],
		deliveryService: createMockDeliveryService(),
		wizardService: null as unknown as IApiServiceContext["wizardService"],
		systemInfoService: createMockSystemInfoService(),
		surveyNudgeService: createMockSurveyNudgeService(),
		blackoutPeriodService:
			null as unknown as IApiServiceContext["blackoutPeriodService"],
		recurringBlackoutRuleService:
			null as unknown as IApiServiceContext["recurringBlackoutRuleService"],
		databaseManagementService:
			null as unknown as IApiServiceContext["databaseManagementService"],
		oauthService: createMockOAuthService(),
		connectionHealthService: createMockConnectionHealthService(),
		encryptionService: createMockEncryptionService(),
		usageDataService: createMockUsageDataService(),
		refinementService:
			null as unknown as IApiServiceContext["refinementService"],
		sizingLogService: null as unknown as IApiServiceContext["sizingLogService"],
		reportService: null as unknown as IApiServiceContext["reportService"],
		reportsApi: null as unknown as IApiServiceContext["reportsApi"],
		...overrides,
		// A test that answers only the levels read still gets an upgrade notes read with no notes, so the notes box
		// stays hidden instead of failing beside the levels it is not about.
		levelService: { ...createMockLevelService(), ...overrides.levelService },
		connectionMappingService: {
			...createMockConnectionMappingService(),
			...overrides.connectionMappingService,
		},
	};
};

// Typed as Mocked so that a check can reach every member as a mock; an inferred type cannot be named in declaration output.
export const createMockVersionService = (): Mocked<IVersionService> => {
	return {
		getCurrentVersion: vi.fn().mockResolvedValue("v1.0.0"),
		isUpdateAvailable: vi.fn().mockResolvedValue(false),
		getNewestVersion: vi.fn().mockResolvedValue("v2.0.0"),
		getNewReleases: vi.fn().mockResolvedValue([]),
		isUpdateSupported: vi.fn().mockResolvedValue(false),
		installUpdate: vi.fn().mockResolvedValue(false),
		getDistributionInfo: vi.fn().mockResolvedValue({
			variantId: "linux.server",
			updateOwner: "lighthouse-internal",
		}),
	};
};

export const createMockUsageDataService = (): IUsageDataService => {
	return {
		// Not sending, nobody has decided, and too new to be asked: the state a fresh instance is
		// actually in, so a test that forgets to override this gets the honest default rather than
		// a consenting one - or one that opens a dialog over whatever it was really testing.
		getState: vi.fn().mockResolvedValue({
			sending: false,
			decision: null,
			mayAsk: false,
			reAskAfterDays: 90,
		}),
		recordDecision: vi.fn().mockResolvedValue("mock-consent-token"),
		revoke: vi.fn().mockResolvedValue(undefined),
		acknowledgeAsked: vi.fn().mockResolvedValue(undefined),
		postEvents: vi.fn().mockResolvedValue(undefined),
	};
};

export const createMockEncryptionService = (): IEncryptionService => {
	const nothingToReport = {
		activeKeyId: "lighthouse-instance",
		keysChangedWhileItRan: false,
		movedCount: 0,
		unreadableCount: 0,
		onActiveKeyCount: 0,
		onRetiredKeyCount: 0,
		plaintextCount: 0,
		secrets: [],
		byConnection: [],
	};

	return {
		getKeyState: vi.fn().mockResolvedValue({
			custody: "GeneratedForThisInstance",
			canMint: true,
			activeKeyId: "lighthouse-instance",
			keyIds: ["lighthouse-instance"],
			keyStorePath: "/app/data/keys",
			legacyDefaultPresent: false,
			secretsUnderPublishedKey: 0,
			readableSecretsNotOnTheActiveKey: 0,
			allowsStartWithUnreadableSecrets: false,
			keySuppliedThrough: null,
		}),
		checkSecrets: vi.fn().mockResolvedValue(nothingToReport),
		rotateKey: vi.fn().mockResolvedValue(nothingToReport),
		reEncryptSecrets: vi.fn().mockResolvedValue(nothingToReport),
	};
};

export const createMockOAuthService = (): IOAuthService => {
	return {
		initiateConnect: vi.fn(),
		disconnect: vi.fn(),
	};
};

export const createMockConnectionHealthService =
	(): IConnectionHealthService => {
		return {
			// An instance with no connections at all, so a test that forgets to override this gets a header
			// with nothing to warn about rather than an invented problem over whatever it was really testing.
			getHealth: vi.fn().mockResolvedValue([]),
			testConnection: vi.fn(),
		};
	};

export const createMockConnectionMappingService =
	(): Mocked<IConnectionMappingService> => {
		return {
			getMapping: vi.fn(),
			getReaders: vi.fn(),
			addType: vi.fn(),
			removeType: vi.fn(),
			getProposals: vi.fn(),
			setStartingTypes: vi.fn(),
			getCopyPreview: vi.fn(),
			copyMapping: vi.fn(),
			saveLevelDefaults: vi.fn(),
		};
	};

// The two levels a fresh install holds, in their seeded words, so a test that forgets to override this
// gets the structure every installation starts with.
/** A structure whose levels name no units of their own, so every unit is called by the instance's Team and Portfolio terms. */
export const levelsFollowingTheTerms = (): ILevelService => ({
	...createMockLevelService(),
	getLevels: vi.fn().mockResolvedValue([]),
});

export const createMockLevelService = (): ILevelService => {
	return {
		getLevels: vi.fn().mockResolvedValue([
			{
				level: 1,
				ordinal: 1,
				unitSingular: "Team",
				unitPlural: "Teams",
				itemSingular: "Work Item",
				itemPlural: "Work Items",
				unitCount: 0,
			},
			{
				level: 2,
				ordinal: 2,
				unitSingular: "Portfolio",
				unitPlural: "Portfolios",
				itemSingular: "Feature",
				itemPlural: "Features",
				unitCount: 0,
			},
		]),
		getLevelsMappedOn: vi.fn().mockResolvedValue([
			{ level: 1, mappedOn: ["Jira prod"] },
			{ level: 2, mappedOn: ["Jira prod"] },
		]),
		getUpgradeNotes: vi.fn().mockResolvedValue({
			needsItemTypes: [],
			typesOnBothLevels: [],
			movedItems: [],
		}),
		dismissTypeOnBothLevels: vi.fn().mockResolvedValue(undefined),
		renameLevel: vi.fn().mockResolvedValue(undefined),
		removeLevelAbove: vi.fn().mockResolvedValue(undefined),
		addLevelOnTop: vi.fn().mockResolvedValue(undefined),
		refreshEveryLevel: vi.fn(),
	};
};

export const createMockTerminologyService = (): ITerminologyService => {
	return {
		getAllTerminology: vi.fn().mockResolvedValue([
			{
				id: 1,
				key: "portfolio",
				defaultValue: "Portfolio",
				description: "Term used for individual portfolios",
				value: "Portfolio",
			},
			{
				id: 2,
				key: "portfolios",
				defaultValue: "Portfolios",
				description: "Term used for multiple portfolios",
				value: "Portfolios",
			},
		]),
		updateTerminology: vi.fn(),
	};
};

export const createMockSuggestionService = (): ISuggestionService => {
	return {
		getTags: vi.fn(),
		getWorkItemTypesForTeams: vi.fn(),
		getWorkItemTypesForProjects: vi.fn(),
		getStatesForTeams: vi.fn(),
		getStatesForProjects: vi.fn(),
	};
};

export const createMockSettingsService = (): ISettingsService => {
	return {
		getDataFreshness: vi.fn().mockResolvedValue([]),
		updateDataFreshness: vi.fn(),
		getFeatureOrdering: vi.fn(),
		updateFeatureOrdering: vi.fn(),
	};
};

export const createMockPortfolioService = (): IPortfolioService => {
	return {
		getPortfolioSettings: vi.fn(),
		createPortfolio: vi.fn(),
		getPortfolios: vi.fn(),
		getPortfolio: vi.fn(),
		refreshForecastsForPortfolio: vi.fn(),
	};
};

export const createMockUnitService = (): IUnitService => {
	return {
		listUnits: vi.fn(),
		createUnit: vi.fn(),
		getUnit: vi.fn(),
		getUnitSettings: vi.fn(),
		validateUnit: vi.fn(),
		saveUnit: vi.fn(),
		getUnitSize: vi.fn(),
		refreshUnit: vi.fn(),
		deleteUnit: vi.fn(),
	};
};

export const createMockTeamService = (): ITeamService => {
	return {
		getTeams: vi.fn(),
		getTeam: vi.fn(),
		getTeamSettings: vi.fn(),
		validateTeamSettings: vi.fn(),
		createTeam: vi.fn(),
		updateForecastsForTeamPortfolios: vi.fn(),
		getForecastFilterSchema: vi.fn().mockResolvedValue({
			fields: [],
			operators: [],
			maxRules: 20,
			maxValueLength: 500,
		}),
	};
};

export const createMockFeatureService = (): IFeatureService => {
	return {
		getAllFeatures: vi.fn().mockResolvedValue([]),
		getFeaturesByReferences: vi.fn(),
		getFeaturesByIds: vi.fn(),
		getFeatureWorkItems: vi.fn(),
		moveFeature: vi.fn().mockResolvedValue(undefined),
		getFeatureList: vi.fn(),
	};
};

export const createMockTeamMetricsService = (): ITeamMetricsService => {
	return {
		getThroughput: vi.fn(),
		getWorkInProgressOverTime: vi.fn(),
		getFeaturesInProgress: vi.fn(),
		getInProgressItems: vi.fn(),
		getCycleTimeData: vi.fn(),
		getCycleTimePercentiles: vi.fn(),
		getWorkItemAgePercentiles: vi.fn(),
		getAgeInStatePercentiles: vi.fn(),
		getSleRisk: vi.fn().mockResolvedValue([]),
		getMultiItemForecastPredictabilityScore: vi.fn(),
		getTotalWorkItemAge: vi.fn(),
		getThroughputPbc: vi.fn(),
		getWipPbc: vi.fn(),
		getTotalWorkItemAgePbc: vi.fn(),
		getCycleTimePbc: vi.fn(),
		getEstimationVsCycleTimeData: vi.fn(),
		getArrivals: vi.fn(),
		getArrivalsPbc: vi.fn(),
		getForecastInputCandidates: vi.fn(),
		getThroughputInfo: vi.fn(),
		getArrivalsInfo: vi.fn(),
		getFeaturesWorkedOnInfo: vi.fn(),
		getSizePercentiles: vi.fn().mockResolvedValue([]),
		getAllFeaturesForSizeChart: vi
			.fn()
			.mockResolvedValue({ items: [], hiddenCount: 0 }),
		getFeatureSizePercentilesInfo: vi.fn(),
		getWipOverviewInfo: vi.fn(),
		getTotalWorkItemAgeInfo: vi.fn(),
		getPredictabilityScoreInfo: vi.fn(),
		getCycleTimePercentilesInfo: vi.fn(),
		getWithinSleInfo: vi.fn(),
		getWithinSleOverTime: vi.fn(),
		getCumulativeStateTimeForTeam: vi.fn().mockResolvedValue({ states: [] }),
		getCumulativeStateTimeItemsForTeam: vi
			.fn()
			.mockResolvedValue({ state: "", items: [] }),
		getCumulativeStateTimeItemsForPortfolio: vi
			.fn()
			.mockResolvedValue({ state: "", items: [] }),
		getCumulativeStateTimeCandidatesForTeam: vi
			.fn()
			.mockResolvedValue({ items: [] }),
		getCumulativeStateTimeCandidatesForPortfolio: vi
			.fn()
			.mockResolvedValue({ items: [] }),
		getFlowEfficiencyInfoForTeam: vi.fn(),
		getFlowEfficiencyInfoForPortfolio: vi.fn(),
		getBlockedCountHistory: vi.fn().mockResolvedValue([]),
		getBlockedItemsAtDate: vi.fn().mockResolvedValue([]),
		getPercentilesOverTime: vi.fn().mockResolvedValue([]),
		getProcessBehaviorOverTime: vi.fn().mockResolvedValue([]),
	};
};

export const createMockProjectMetricsService = (): IProjectMetricsService => {
	return {
		getThroughput: vi.fn().mockResolvedValue({ data: [], total: 0 }),
		getWorkInProgressOverTime: vi
			.fn()
			.mockResolvedValue({ data: [], total: 0 }),
		getInProgressItems: vi.fn().mockResolvedValue([]),
		getCycleTimeData: vi.fn().mockResolvedValue([]),
		getCycleTimePercentiles: vi.fn().mockResolvedValue([]),
		getWorkItemAgePercentiles: vi.fn().mockResolvedValue([]),
		getAgeInStatePercentiles: vi.fn().mockResolvedValue([]),
		getMultiItemForecastPredictabilityScore: vi.fn(),
		getSizePercentiles: vi.fn(),
		getTotalWorkItemAge: vi.fn(),
		getAllFeaturesForSizeChart: vi
			.fn()
			.mockResolvedValue({ items: [], hiddenCount: 0 }),
		getThroughputPbc: vi.fn(),
		getWipPbc: vi.fn(),
		getTotalWorkItemAgePbc: vi.fn(),
		getCycleTimePbc: vi.fn(),
		getFeatureSizePbc: vi.fn(),
		getEstimationVsCycleTimeData: vi.fn(),
		getFeatureSizeEstimation: vi.fn(),
		getArrivals: vi.fn(),
		getArrivalsPbc: vi.fn(),
		getThroughputInfo: vi.fn(),
		getArrivalsInfo: vi.fn(),
		getFeatureSizePercentilesInfo: vi.fn(),
		getWipOverviewInfo: vi.fn(),
		getTotalWorkItemAgeInfo: vi.fn(),
		getPredictabilityScoreInfo: vi.fn(),
		getCycleTimePercentilesInfo: vi.fn(),
		getWithinSleInfo: vi.fn(),
		getWithinSleOverTime: vi.fn(),
		getCumulativeStateTimeForTeam: vi.fn().mockResolvedValue({ states: [] }),
		getCumulativeStateTimeItemsForTeam: vi
			.fn()
			.mockResolvedValue({ state: "", items: [] }),
		getCumulativeStateTimeItemsForPortfolio: vi
			.fn()
			.mockResolvedValue({ state: "", items: [] }),
		getCumulativeStateTimeCandidatesForTeam: vi
			.fn()
			.mockResolvedValue({ items: [] }),
		getCumulativeStateTimeCandidatesForPortfolio: vi
			.fn()
			.mockResolvedValue({ items: [] }),
		getFlowEfficiencyInfoForTeam: vi.fn(),
		getFlowEfficiencyInfoForPortfolio: vi.fn(),
		getBlockedCountHistory: vi.fn().mockResolvedValue([]),
		getBlockedItemsAtDate: vi.fn().mockResolvedValue([]),
		getPercentilesOverTime: vi.fn().mockResolvedValue([]),
		getProcessBehaviorOverTime: vi.fn().mockResolvedValue([]),
	};
};

export const createMockWorkTrackingSystemService =
	(): IWorkTrackingSystemService => {
		return {
			getConfiguredWorkTrackingSystems: vi.fn().mockResolvedValue([{ id: 1 }]),
			getConnectionSummaries: vi.fn().mockResolvedValue([{ id: 1 }]),
			getAdditionalFields: vi.fn(() => new Promise<never>(() => {})),
			saveAdditionalFields: vi.fn(),
			getWriteBackMappings: vi.fn(() => new Promise<never>(() => {})),
			saveWriteBackMappings: vi.fn(),
			getWorkTrackingSystems: vi.fn(),
			addNewWorkTrackingSystemConnection: vi.fn(),
			updateWorkTrackingSystemConnection: vi.fn(),
			deleteWorkTrackingSystemConnection: vi.fn(),
			validateWorkTrackingSystemConnection: vi
				.fn()
				.mockResolvedValue({ isValid: false }),
		};
	};

export const createMockUpdateSubscriptionService =
	(): IUpdateSubscriptionService => {
		return {
			subscribeToAllUpdates: vi.fn(),
			unsubscribeFromAllUpdates: vi.fn(),
			subscribeToFeatureUpdates: vi.fn(),
			subscribeToForecastUpdates: vi.fn(),
			subscribeToTeamUpdates: vi.fn(),
			getUpdateStatus: vi.fn(),
			getGlobalUpdateStatus: vi.fn(),
			getRunningTasks: vi.fn().mockResolvedValue([]),
			cancelTask: vi.fn().mockResolvedValue(undefined),
			cancelAllTasks: vi.fn().mockResolvedValue(undefined),
			unsubscribeFromFeatureUpdates: vi.fn().mockResolvedValue(undefined),
			unsubscribeFromForecastUpdates: vi.fn().mockResolvedValue(undefined),
			unsubscribeFromTeamUpdates: vi.fn().mockResolvedValue(undefined),
		};
	};

export const createMockOptionalFeatureService = (): IOptionalFeatureService => {
	return {
		getAllFeatures: vi.fn(),
		getFeatureByKey: vi.fn(),
		updateFeature: vi.fn(),
	};
};

export const createMockLogService = (): ILogService => {
	return {
		// An instance that has had nothing go wrong, so a test that forgets to override this gets a quiet
		// popover rather than an invented failure over whatever it was really testing.
		getRecentProblems: vi.fn().mockResolvedValue([]),
		getLogs: vi.fn(),
		getLogLevel: vi.fn(),
		getSupportedLogLevels: vi.fn(),
		setLogLevel: vi.fn(),
		downloadLogs: vi.fn(),
	};
};

export const createMockLicensingService = (): ILicensingService => {
	return {
		getLicenseStatus: vi.fn(),
		importLicense: vi.fn(),
		clearLicense: vi.fn(),
	};
};

export const createMockRbacService = (): IRbacService => {
	return {
		getStatus: vi.fn(),
		getUsers: vi.fn(),
		getAuthorizationSummary: vi.fn().mockResolvedValue({
			isRbacEnabled: true,
			isSystemAdmin: true,
			canCreateTeam: true,
			canCreatePortfolio: true,
		}),
		bootstrapCurrentUserAsSystemAdmin: vi.fn(),
		grantSystemAdmin: vi.fn(),
		revokeSystemAdmin: vi.fn(),
		getTeamMembers: vi.fn().mockResolvedValue([]),
		upsertTeamMember: vi.fn(),
		removeTeamMember: vi.fn(),
		getPortfolioMembers: vi.fn().mockResolvedValue([]),
		upsertPortfolioMember: vi.fn(),
		removePortfolioMember: vi.fn(),
		getGroupMappings: vi.fn().mockResolvedValue([]),
		getTeamGroupMappings: vi.fn().mockResolvedValue([]),
		getPortfolioGroupMappings: vi.fn().mockResolvedValue([]),
		getTeamSystemWideRules: vi.fn().mockResolvedValue([]),
		getPortfolioSystemWideRules: vi.fn().mockResolvedValue([]),
		getEveryoneSignedIn: vi
			.fn()
			.mockResolvedValue({ everyoneCanView: false, concurrencyToken: "" }),
		setEveryoneSignedIn: vi.fn(),
		createGroupMapping: vi.fn(),
		removeGroupMapping: vi.fn(),
		deleteUser: vi.fn(),
	};
};

export const createMockDeliveryService = (): IDeliveryService => {
	return {
		getByUpperUnit: vi.fn().mockResolvedValue({ active: [], archived: [] }),
		create: vi.fn().mockResolvedValue(undefined),
		update: vi.fn().mockResolvedValue(undefined),
		delete: vi.fn().mockResolvedValue(undefined),
		archive: vi.fn().mockResolvedValue(undefined),
		unarchive: vi.fn().mockResolvedValue(undefined),
		getRuleSchema: vi.fn().mockResolvedValue({ fields: [] }),
		validateRules: vi.fn().mockResolvedValue([]),
		getMetricsHistory: vi.fn().mockResolvedValue({
			deliveryDate: new Date(),
			firstSnapshotDate: null,
			points: [],
		}),
		getNotes: vi.fn().mockResolvedValue([]),
		updateNote: vi.fn(),
		deleteNote: vi.fn().mockResolvedValue(undefined),
		addNote: vi.fn().mockResolvedValue({
			id: 1,
			deliveryId: 1,
			text: "",
			createdAt: "2026-08-21T10:00:00Z",
			createdOn: "2026-08-21",
			lastEditedAt: null,
			lastEditedOn: null,
			authorDisplayName: null,
		}),
		getDeliverySources: vi.fn().mockResolvedValue([]),
		getDeliverySourceOptions: vi.fn().mockResolvedValue([]),
		previewDeliverySource: vi.fn().mockResolvedValue({
			name: "",
			date: new Date("2026-08-21T10:00:00Z"),
			features: [],
			emptyBecause: "None",
		}),
	};
};

export const createMockSystemInfoService = (): ISystemInfoService => {
	return {
		getSystemInfo: vi.fn().mockResolvedValue({
			os: "test",
			runtime: "test",
			architecture: "test",
			processId: 0,
			databaseProvider: "sqlite",
			databaseConnection: null,
			logPath: null,
		}),
		getRefreshLogs: vi.fn(),
		getBackendSbom: vi.fn(),
		getFrontendSbom: vi.fn(),
	};
};

export const createMockSurveyNudgeService = (): ISurveyNudgeService => {
	return {
		getState: vi.fn().mockResolvedValue({ nextEligibleAt: null }),
		recordAction: vi.fn().mockResolvedValue(undefined),
	};
};

const createMockCrudService = () => ({
	getAll: vi.fn().mockResolvedValue([]),
	create: vi.fn(),
	update: vi.fn(),
	delete: vi.fn(),
});

export const createMockBlackoutPeriodService = (): IBlackoutPeriodService =>
	createMockCrudService();

export const createMockRecurringBlackoutRuleService =
	(): IRecurringBlackoutRuleService => createMockCrudService();

export const createMockApiKeyService = (): IApiKeyService => {
	return {
		getApiKeys: vi.fn().mockResolvedValue([]),
		createApiKey: vi.fn(),
		deleteApiKey: vi.fn(),
	};
};
