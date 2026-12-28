import { graphql } from "../../../generated";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { readOf } from "./metricRead";

const document = graphql(`
	query ForecastInputCandidates($level: Int!, $number: Int!) {
		unit(level: $level, number: $number) {
			forecastInputCandidates {
				currentWipCount
				backlogCount
				features {
					id
					name
					remainingWork
				}
			}
		}
	}
`);

/** What a forecast can start from today. */
export const forecastInputCandidatesRead = readOf({
	name: "forecastInputCandidates",
	askedOf: () => ({}),
	answer: async (unitKey) => {
		const { unit } = await askGraphQl(document, unitKey);
		const found = unit?.forecastInputCandidates;
		return found ? { ...found, features: [...found.features] } : undefined;
	},
	failureMessage: "Error loading forecast input candidates:",
});
