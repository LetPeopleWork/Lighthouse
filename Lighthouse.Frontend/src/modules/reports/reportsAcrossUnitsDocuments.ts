import { graphql } from "../../generated";

export const allReportsQuery = graphql(`
	query AllReports {
		reports {
			id
			name
			templateKey
			createdOn
			thenRebuildable
			level
			number
			unitName
		}
	}
`);

export const reportCreationOptionsQuery = graphql(`
	query ReportCreationOptions {
		reportCreationOptions {
			today
			minimumLengthDays
			templates {
				templateKey
				metricKeys {
					leaf
					upper
				}
				metrics {
					key
					numbers
					startingNumbers
				}
				charts {
					leaf {
						key
						settings
						columns
					}
					upper {
						key
						settings
						columns
					}
				}
			}
			units {
				level
				number
				name
				earliestStart
			}
		}
	}
`);

export const createReportsMutation = graphql(`
	mutation CreateReports($units: [UnitKey!]!, $report: NewReport!) {
		createReports(units: $units, report: $report) {
			outcomes {
				level
				number
				unitName
				reportId
				refusal {
					reason
					earliestStart
				}
			}
			refusal {
				reason
				earliestStart
			}
		}
	}
`);

export const deleteReportsMutation = graphql(`
	mutation DeleteReports($ids: [Int!]!) {
		deleteReports(ids: $ids) {
			outcomes {
				reportId
				removed
				reason
			}
			refusal {
				reason
				earliestStart
			}
		}
	}
`);
