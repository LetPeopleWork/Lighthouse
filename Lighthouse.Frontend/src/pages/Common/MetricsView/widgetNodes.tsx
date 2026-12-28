import type { ReactNode } from "react";
import EstimationVsCycleTimeChart from "../../../components/Common/Charts/EstimationVsCycleTimeChart";
import FeatureSizeScatterPlotChart from "../../../components/Common/Charts/FeatureSizeScatterPlotChart";
import WorkDistributionChart from "../../../components/Common/Charts/WorkDistributionChart";
import type { IFeature } from "../../../models/Feature";
import type { IEstimationVsCycleTimeResponse } from "../../../models/Metrics/EstimationVsCycleTimeData";
import type { IFeatureSizeEstimationResponse } from "../../../models/Metrics/FeatureSizeEstimationData";
import type { IFeatureSizePercentilesInfo } from "../../../models/Metrics/InfoWidgetData";
import type { INamedCycleTimeDefinition } from "../../../models/Metrics/NamedCycleTime";
import type { IPercentileValue } from "../../../models/PercentileValue";
import type { IWorkItem } from "../../../models/WorkItem";
import type { SleRiskAtRiskSummary } from "../../../utils/charts/sleRisk";
import FeatureSizePercentilesWidget from "./FeatureSizePercentilesWidget";
import FeaturesWorkedOnWidget from "./FeaturesWorkedOnWidget";
import SleRiskWidget from "./SleRiskWidget";

function buildInfoNodes(ctx: {
	featureSizePercentilesInfo: IFeatureSizePercentilesInfo | null;
}): Record<string, ReactNode | null> {
	return {
		featureSizePercentiles: ctx.featureSizePercentilesInfo ? (
			<FeatureSizePercentilesWidget data={ctx.featureSizePercentilesInfo} />
		) : null,
	};
}

export function buildWidgetNodes(ctx: {
	ownerType: "team" | "portfolio";
	inProgressItems: IWorkItem[];
	/** How many Features the Team works on, those the reader may not open included. */
	featuresWorkedOnTotal: number | undefined;
	featureWip: number | undefined;
	featuresTerm: string;
	cycleTimeData: IWorkItem[];
	namedCycleTimeDefinitions: INamedCycleTimeDefinition[];
	allFeaturesForSizeChart: IFeature[];
	/** Null while nobody knows. */
	hiddenFeaturesForSizeChart: number | null;
	sizePercentileValues: IPercentileValue[];
	featureSizeEstimationData: IFeatureSizeEstimationResponse | null;
	estimationVsCycleTimeData: IEstimationVsCycleTimeResponse | null;
	workItemLookup: Map<number, IWorkItem>;
	featureSizePercentilesInfo: IFeatureSizePercentilesInfo | null;
	sleRiskAtRisk: SleRiskAtRiskSummary | undefined;
}): Record<string, ReactNode | null> {
	const nodes: Record<string, ReactNode | null> = {
		sleRisk: <SleRiskWidget atRisk={ctx.sleRiskAtRisk} />,
		featuresWorkedOnOverview:
			ctx.featuresWorkedOnTotal === undefined ? null : (
				<FeaturesWorkedOnWidget
					featureCount={ctx.featuresWorkedOnTotal}
					featureWip={ctx.featureWip}
					title={`${ctx.featuresTerm} being Worked On`}
				/>
			),
		workDistribution: (
			<WorkDistributionChart
				workItems={
					[...ctx.cycleTimeData, ...ctx.inProgressItems] as IWorkItem[]
				}
				title="Work Distribution"
				ownerKind={ctx.ownerType}
			/>
		),
		estimationVsCycleTime:
			ctx.estimationVsCycleTimeData?.status !== "NotConfigured" &&
			ctx.estimationVsCycleTimeData ? (
				<EstimationVsCycleTimeChart
					data={ctx.estimationVsCycleTimeData}
					workItemLookup={ctx.workItemLookup}
					ownerKind={ctx.ownerType}
				/>
			) : null,
		featureSize: (
			<FeatureSizeScatterPlotChart
				sizeDataPoints={ctx.allFeaturesForSizeChart}
				hiddenCount={ctx.hiddenFeaturesForSizeChart}
				sizePercentileValues={ctx.sizePercentileValues}
				estimationData={ctx.featureSizeEstimationData ?? undefined}
				ownerKind={ctx.ownerType}
			/>
		),
	};

	Object.assign(nodes, buildInfoNodes(ctx));

	return nodes;
}
