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
		notesInPdf
		sections {
			id
			metricSettings {
				numbers
			}
		}
		metrics {
			daysBack
			from
			to
			sections {
				id
				chart
				title
				showChart
				list {
					columns
					orderBy
					descending
					first
				}
				settings {
					sleLine
					percentileLines
					hideOutliers
					namedCycleTime
					ageLinesFrom
					background
					sizeAgainst
					states
					filtered
					wipLimitLine
					trendLine
					percentilesOf
					horizonDays
					metric
				}
			}
		}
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
