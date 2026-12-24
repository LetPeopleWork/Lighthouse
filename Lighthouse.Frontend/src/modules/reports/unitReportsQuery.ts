import { graphql } from "../../generated";

export const unitReportsQuery = graphql(`
	query UnitReports($level: Int!, $number: Int!) {
		unit(level: $level, number: $number) {
			reports {
				creationBlockedByCap
				communityCap
				reports {
					id
					name
					templateKey
					createdOn
					thenRebuildable
				}
			}
		}
	}
`);
