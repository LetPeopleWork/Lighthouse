import { createContext } from "react";
import type { IDemoDataService } from "../../models/DemoData/IDemoData";
import { type IReportsApi, ReportsApi } from "../../modules/reports/ReportsApi";
import {
	type IUpdateSubscriptionService,
	UpdateSubscriptionService,
} from "../UpdateSubscriptionService";
import { ApiKeyService, type IApiKeyService } from "./ApiKeyService";
import { AuthService, type IAuthService } from "./AuthService";
import {
	BlackoutPeriodService,
	type IBlackoutPeriodService,
} from "./BlackoutPeriodService";
import {
	ConnectionHealthService,
	type IConnectionHealthService,
} from "./ConnectionHealthService";
import {
	ConnectionMappingService,
	type IConnectionMappingService,
} from "./ConnectionMappingService";
import {
	DatabaseManagementService,
	type IDatabaseManagementService,
} from "./DatabaseManagementService";
import { DeliveryService, type IDeliveryService } from "./DeliveryService";
import { DemoDataService } from "./DemoDataService";
import {
	EncryptionService,
	type IEncryptionService,
} from "./EncryptionService";
import { FeatureService, type IFeatureService } from "./FeatureService";
import { ForecastService, type IForecastService } from "./ForecastService";
import { type ILevelService, LevelService } from "./LevelService";
import { type ILicensingService, LicensingService } from "./LicensingService";
import { type ILogService, LogService } from "./LogService";
import type {
	IProjectMetricsService,
	ITeamMetricsService,
} from "./MetricsService";
import { type IOAuthService, OAuthService } from "./OAuthService";
import {
	type IOptionalFeatureService,
	OptionalFeatureService,
} from "./OptionalFeatureService";
import { type IPortfolioService, PortfolioService } from "./PortfolioService";
import { ProjectMetricsService } from "./ProjectMetricsService";
import { type IRbacService, RbacService } from "./RbacService";
import {
	type IRecurringBlackoutRuleService,
	RecurringBlackoutRuleService,
} from "./RecurringBlackoutRuleService";
import {
	type IRefinementService,
	RefinementService,
} from "./RefinementService";
import { type IReportService, ReportService } from "./ReportService";
import { type ISettingsService, SettingsService } from "./SettingsService";
import { type ISizingLogService, SizingLogService } from "./SizingLogService";
import {
	type ISuggestionService,
	SuggestionService,
} from "./SuggestionService";
import {
	type ISurveyNudgeService,
	SurveyNudgeService,
} from "./SurveyNudgeService";
import {
	type ISystemInfoService,
	SystemInfoService,
} from "./SystemInfoService";
import { TeamMetricsService } from "./TeamMetricsService";
import { type ITeamService, TeamService } from "./TeamService";
import {
	type ITerminologyService,
	TerminologyService,
} from "./TerminologyService";
import { type IUnitService, UnitService } from "./UnitService";
import { type IUsageDataService, UsageDataService } from "./UsageDataService";
import { type IVersionService, VersionService } from "./VersionService";
import { type IWizardService, WizardService } from "./WizardService";
import {
	type IWorkTrackingSystemService,
	WorkTrackingSystemService,
} from "./WorkTrackingSystemService";

export interface IApiServiceContext {
	authService: IAuthService;
	apiKeyService: IApiKeyService;
	forecastService: IForecastService;
	logService: ILogService;
	portfolioService: IPortfolioService;
	settingsService: ISettingsService;
	teamService: ITeamService;
	unitService: IUnitService;
	teamMetricsService: ITeamMetricsService;
	portfolioMetricsService: IProjectMetricsService;
	versionService: IVersionService;
	workTrackingSystemService: IWorkTrackingSystemService;
	optionalFeatureService: IOptionalFeatureService;
	updateSubscriptionService: IUpdateSubscriptionService;
	suggestionService: ISuggestionService;
	featureService: IFeatureService;
	terminologyService: ITerminologyService;
	licensingService: ILicensingService;
	levelService: ILevelService;
	connectionMappingService: IConnectionMappingService;
	rbacService: IRbacService;
	demoDataService: IDemoDataService;
	deliveryService: IDeliveryService;
	wizardService: IWizardService;
	systemInfoService: ISystemInfoService;
	surveyNudgeService: ISurveyNudgeService;
	blackoutPeriodService: IBlackoutPeriodService;
	recurringBlackoutRuleService: IRecurringBlackoutRuleService;
	databaseManagementService: IDatabaseManagementService;
	oauthService: IOAuthService;
	connectionHealthService: IConnectionHealthService;
	encryptionService: IEncryptionService;
	usageDataService: IUsageDataService;
	refinementService: IRefinementService;
	sizingLogService: ISizingLogService;
	reportService: IReportService;
	reportsApi: IReportsApi;
}

const defaultServices: IApiServiceContext = {
	authService: new AuthService(),
	apiKeyService: new ApiKeyService(),
	forecastService: new ForecastService(),
	logService: new LogService(),
	portfolioService: new PortfolioService(),
	settingsService: new SettingsService(),
	teamService: new TeamService(),
	unitService: new UnitService(),
	teamMetricsService: new TeamMetricsService(),
	portfolioMetricsService: new ProjectMetricsService(),
	versionService: new VersionService(),
	workTrackingSystemService: new WorkTrackingSystemService(),
	optionalFeatureService: new OptionalFeatureService(),
	updateSubscriptionService: new UpdateSubscriptionService(),
	suggestionService: new SuggestionService(),
	featureService: new FeatureService(),
	terminologyService: new TerminologyService(),
	licensingService: new LicensingService(),
	levelService: new LevelService(),
	connectionMappingService: new ConnectionMappingService(),
	rbacService: new RbacService(),
	demoDataService: new DemoDataService(),
	deliveryService: new DeliveryService(),
	wizardService: new WizardService(),
	systemInfoService: new SystemInfoService(),
	surveyNudgeService: new SurveyNudgeService(),
	blackoutPeriodService: new BlackoutPeriodService(),
	recurringBlackoutRuleService: new RecurringBlackoutRuleService(),
	databaseManagementService: new DatabaseManagementService(),
	oauthService: new OAuthService(),
	connectionHealthService: new ConnectionHealthService(),
	encryptionService: new EncryptionService(),
	usageDataService: new UsageDataService(),
	refinementService: new RefinementService(),
	sizingLogService: new SizingLogService(),
	reportService: new ReportService(),
	reportsApi: new ReportsApi(),
};

export function getApiServices(): IApiServiceContext {
	return defaultServices;
}

export const ApiServiceContext =
	createContext<IApiServiceContext>(defaultServices);
