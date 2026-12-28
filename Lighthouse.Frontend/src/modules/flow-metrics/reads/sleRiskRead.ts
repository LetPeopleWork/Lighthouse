import { graphql } from "../../../generated";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { readOf } from "./metricRead";

const document = graphql(`
	query SleRisk($level: Int!, $number: Int!) {
		unit(level: $level, number: $number) {
			sleRisk {
				referenceId
				risk
				finishedItemsStillOpenAtThisAge
				finishedItemsThatWentOnToMiss
			}
		}
	}
`);

/** The risk is a claim about today, so no dates are asked and another range asks nothing again. */
export const sleRiskRead = readOf({
	name: "sleRisk",
	askedOf: () => ({}),
	answer: async (unitKey) => {
		const { unit } = await askGraphQl(document, unitKey);
		return unit ? [...(unit.sleRisk ?? [])] : undefined;
	},
	failureMessage: "Error fetching SLE risk:",
});
