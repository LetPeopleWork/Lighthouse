import { graphql } from "../../generated";

/** Everything a screen shows of one report, asked for the same way when it is read and after it is saved. */
graphql(`
	fragment ReportContent on Report {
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
`);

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
