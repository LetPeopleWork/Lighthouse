import type {
	IFeatureSizeMetricsService,
	IProjectMetricsService,
	ITeamMetricsService,
} from "../services/Api/MetricsService";
import type { MetricsFetchKey } from "./metricsFetchKeys";

// Feature sizes alone do not make a Portfolio: a Team has them too. The size estimate is configured
// on a Portfolio only, so a Team is never treated as one, even when its service happens to carry
// that method.
function isProjectMetricsService(
	service: object,
): service is IProjectMetricsService {
	return (
		providesFeatureSize(service) &&
		"getFeatureSizeEstimation" in service &&
		!isTeamOwnedMetricsService(service)
	);
}

// Teams and Portfolios both have Feature sizes; a Team counts only its own Work Items in each.
function providesFeatureSize(
	service: object,
): service is IFeatureSizeMetricsService {
	return (
		"getAllFeaturesForSizeChart" in service &&
		"getSizePercentiles" in service &&
		"getFeatureSizePercentilesInfo" in service
	);
}

function isTeamMetricsService(service: object): service is ITeamMetricsService {
	return "getFeaturesWorkedOnInfo" in service;
}

// The risk is a team question — a feature can sit in several portfolios, each with its own target —
// so only the team service answers it, and its presence is what says which kind of service this is.
function providesSleRisk(service: object): service is ITeamMetricsService {
	return "getSleRisk" in service;
}

// Owner type is discriminated exactly as BaseMetricsView does it, on `getFeaturesInProgress`.
// Deliberately NOT isTeamMetricsService: that predicate keys off getFeaturesWorkedOnInfo, which
// portfolio-shaped services also expose, so it answers "does this service report features worked
// on", not "is this a team".
export function isTeamOwnedMetricsService(service: object): boolean {
	return "getFeaturesInProgress" in service;
}

// Whether this owner has the question at all. A key that does not apply is never asked, and is
// never waited for either. Every key is listed, so a new one does not build until someone says
// which owners can ask it.
export function applicabilityFor(
	service: object,
): Record<MetricsFetchKey, boolean> {
	const isPortfolioShaped = isProjectMetricsService(service);
	const hasFeatureSizes = providesFeatureSize(service);
	return {
		throughput: true,
		inProgressItems: true,
		wipOverTime: true,
		cycleTimeData: true,
		estimationVsCycleTime: true,
		sleRisk: providesSleRisk(service),
		featureSizeData: hasFeatureSizes,
		featureSizeEstimation: isPortfolioShaped,
		featureSizePercentilesInfo: hasFeatureSizes,
		featuresWorkedOnInfo: isTeamMetricsService(service),
	};
}
