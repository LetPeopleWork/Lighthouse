import type { ReactNode } from "react";
import type { INamedCycleTimeDefinition } from "../../../models/Metrics/NamedCycleTime";
import type { IWorkItem } from "../../../models/WorkItem";
import type { SleRiskAtRiskSummary } from "../../../utils/charts/sleRisk";
import FeaturesWorkedOnWidget from "./FeaturesWorkedOnWidget";
import SleRiskWidget from "./SleRiskWidget";

export function buildWidgetNodes(ctx: {
	ownerType: "team" | "portfolio";
	inProgressItems: IWorkItem[];
	/** How many Features the Team works on, those the reader may not open included. */
	featuresWorkedOnTotal: number | undefined;
	featureWip: number | undefined;
	featuresTerm: string;
	namedCycleTimeDefinitions: INamedCycleTimeDefinition[];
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
	};

	return nodes;
}
