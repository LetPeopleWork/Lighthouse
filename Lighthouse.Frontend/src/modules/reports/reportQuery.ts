import { graphql } from "../../generated";

export const reportQuery = graphql(`
	query Report($level: Int!, $number: Int!, $id: Int!) {
		unit(level: $level, number: $number) {
			report(id: $id) {
				report {
					id
					name
					templateKey
					createdOn
					concurrencyToken
					shownMetricKeys
					thenAndNow {
						thenWindow {
							start
							end
							lengthDays
						}
						nowWindow {
							start
							end
							lengthDays
						}
						thenRebuildable
						metrics {
							key
							atThen {
								number
								value
								sampleSize
								absentReason
							}
							atNow {
								number
								value
								sampleSize
								absentReason
							}
						}
					}
				}
				refusal {
					reason
					earliestStart
				}
			}
		}
	}
`);
