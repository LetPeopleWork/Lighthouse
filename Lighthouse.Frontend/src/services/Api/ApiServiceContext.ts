import { createContext } from "react";
import type { IDemoDataService } from "../../models/DemoData/IDemoData";
import {
	ConnectionsApi,
	type IConnectionsApi,
} from "../../modules/connections/ConnectionsApi";
import {
	ConnectionMappingApi,
	type IConnectionMappingApi,
} from "../../modules/organisation/ConnectionMappingApi";
import {
	type ILevelsApi,
	LevelsApi,
} from "../../modules/organisation/LevelsApi";
import {
	type IOrganisationApi,
	OrganisationApi,
} from "../../modules/organisation/OrganisationApi";
import { type IReportsApi, ReportsApi } from "../../modules/reports/ReportsApi";
import {
	type IUpdateSubscriptionService,
	UpdateSubscriptionService,
} from "../UpdateSubscriptionService";
import { ApiKeyService, type IApiKeyService } from "./ApiKeyService";
import { AuthService, type IAuthService } from "./AuthService";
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
import { type ILicensingService, LicensingService } from "./LicensingService";
import { type ILogService, LogService } from "./LogService";
import { type IPortfolioService, PortfolioService } from "./PortfolioService";
import { type IRbacService, RbacService } from "./RbacService";
import {
	type IRefinementService,
	RefinementService,
} from "./RefinementService";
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
import { type ITeamService, TeamService } from "./TeamService";
import { type IUnitService, UnitService } from "./UnitService";
import { type IUsageDataService, UsageDataService } from "./UsageDataService";
import { type IVersionService, VersionService } from "./VersionService";

export interface IApiServiceContext {
	authService: IAuthService;
	apiKeyService: IApiKeyService;
	logService: ILogService;
	portfolioService: IPortfolioService;
	teamService: ITeamService;
	unitService: IUnitService;
	versionService: IVersionService;
	updateSubscriptionService: IUpdateSubscriptionService;
	suggestionService: ISuggestionService;
	featureService: IFeatureService;
	licensingService: ILicensingService;
	levelService: ILevelsApi;
	connectionMappingApi: IConnectionMappingApi;
	connectionMappingService: IConnectionMappingService;
	rbacService: IRbacService;
	demoDataService: IDemoDataService;
	deliveryService: IDeliveryService;
	systemInfoService: ISystemInfoService;
	surveyNudgeService: ISurveyNudgeService;
	databaseManagementService: IDatabaseManagementService;
	encryptionService: IEncryptionService;
	usageDataService: IUsageDataService;
	refinementService: IRefinementService;
	sizingLogService: ISizingLogService;
	reportsApi: IReportsApi;
	connectionsApi: IConnectionsApi;
	organisationApi: IOrganisationApi;
}

const defaultServices: IApiServiceContext = {
	authService: new AuthService(),
	apiKeyService: new ApiKeyService(),
	logService: new LogService(),
	portfolioService: new PortfolioService(),
	teamService: new TeamService(),
	unitService: new UnitService(),
	versionService: new VersionService(),
	updateSubscriptionService: new UpdateSubscriptionService(),
	suggestionService: new SuggestionService(),
	featureService: new FeatureService(),
	licensingService: new LicensingService(),
	levelService: new LevelsApi(),
	connectionMappingApi: new ConnectionMappingApi(),
	connectionMappingService: new ConnectionMappingService(),
	rbacService: new RbacService(),
	demoDataService: new DemoDataService(),
	deliveryService: new DeliveryService(),
	systemInfoService: new SystemInfoService(),
	surveyNudgeService: new SurveyNudgeService(),
	databaseManagementService: new DatabaseManagementService(),
	encryptionService: new EncryptionService(),
	usageDataService: new UsageDataService(),
	refinementService: new RefinementService(),
	sizingLogService: new SizingLogService(),
	reportsApi: new ReportsApi(),
	connectionsApi: new ConnectionsApi(),
	organisationApi: new OrganisationApi(),
};

export function getApiServices(): IApiServiceContext {
	return defaultServices;
}

export const ApiServiceContext =
	createContext<IApiServiceContext>(defaultServices);
