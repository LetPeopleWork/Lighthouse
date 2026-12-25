import { graphql } from "../../generated";

export const reportQuery = graphql(`
	query Report($level: Int!, $number: Int!, $id: Int!) {
		unit(level: $level, number: $number) {
			report(id: $id) {
				report {
					...ReportContent
				}
				refusal {
					reason
					earliestStart
				}
			}
		}
	}
`);
