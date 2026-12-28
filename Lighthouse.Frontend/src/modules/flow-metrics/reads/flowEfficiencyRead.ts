import { graphql } from "../../../generated";
import type { IFlowEfficiencyInfo } from "../../../models/Metrics/FlowEfficiencyInfo";
import { metricRead } from "./metricRead";

export const flowEfficiencyRead = metricRead({
	name: "flowEfficiency",
	document: graphql(`
		query FlowEfficiency($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					flowEfficiency {
					isConfigured
					hasDataInScope
					efficiencyPercent
					totalDoingDays
					waitDays
				}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ flowEfficiency }): IFlowEfficiencyInfo => ({
		...flowEfficiency,
	}),
	failureMessage: "Error fetching flow efficiency:",
});
