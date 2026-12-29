import { graphql } from "../../generated";

export const unitReportsQuery = graphql(`
	query UnitReports($level: Int!, $number: Int!) {
		unit(level: $level, number: $number) {
			reports {
				reports {
					id
					name
					templateKey
					createdOn
					thenRebuildable
				}
			}
			reportCreation {
				blockedByLimit
				freeLimit
				blockedTemplateKeys
			}
		}
	}
`);
