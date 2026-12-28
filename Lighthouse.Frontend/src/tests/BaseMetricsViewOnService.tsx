import type { IFeature } from "../models/Feature";
import type { IFeatureOwner } from "../models/IFeatureOwner";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	TEAM_LEVEL,
} from "../models/Mapping/UnitLevel";
import type { OpenToReader } from "../models/OpenToReader";
import type { IWorkItem } from "../models/WorkItem";
import {
	type BaseMetricsViewProps,
	BaseMetricsView as MetricsView,
} from "../pages/Common/MetricsView/BaseMetricsView";
import type { IMetricsService } from "../services/Api/MetricsService";
import { flowMetricsComeFrom } from "./flowMetricsFromService";

/**
 * The Metrics tab with every answer taken from the metrics service it is given, those it asks over GraphQL included.
 * The test file also stands `flowMetricsFromService` in for `askGraphQl`.
 */
export function BaseMetricsView<
	T extends IWorkItem | IFeature,
	E extends IFeatureOwner,
>(
	props: Readonly<
		Omit<
			BaseMetricsViewProps<T, E>,
			"level" | "metricsService" | "featuresInProgress"
		> & {
			metricsService: IMetricsService<T>;
			featuresInProgress?: OpenToReader<IWorkItem>;
		}
	>,
) {
	// The Features in progress a test hands the tab are what its server answers.
	const { featuresInProgress } = props;
	flowMetricsComeFrom(
		featuresInProgress
			? new Proxy(props.metricsService, {
					get: (service, name) =>
						name === "getFeaturesInProgress"
							? async () => featuresInProgress
							: Reflect.get(service, name),
				})
			: props.metricsService,
	);
	const level =
		"getFeaturesInProgress" in props.metricsService
			? TEAM_LEVEL
			: LEVEL_ABOVE_THE_LEAF_UNITS;
	return <MetricsView {...props} level={level} />;
}
