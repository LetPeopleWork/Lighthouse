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
			metricsService: object;
			featuresInProgress?: OpenToReader<IWorkItem>;
		}
	>,
) {
	// The Features in progress a test hands the tab are what its server answers.
	const { featuresInProgress, metricsService, ...viewProps } = props;
	flowMetricsComeFrom(
		featuresInProgress
			? new Proxy(metricsService, {
					get: (service, name) =>
						name === "getFeaturesInProgress"
							? async () => featuresInProgress
							: Reflect.get(service, name),
				})
			: metricsService,
	);
	const level =
		"getFeaturesInProgress" in metricsService
			? TEAM_LEVEL
			: LEVEL_ABOVE_THE_LEAF_UNITS;
	return (
		<MetricsView
			{...viewProps}
			level={level}
			metricsService={
				metricsService as BaseMetricsViewProps<T, E>["metricsService"]
			}
		/>
	);
}
