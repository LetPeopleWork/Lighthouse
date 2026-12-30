import { graphql } from "../../generated";

export const reportTemplatesQuery = graphql(`
	query ReportTemplates($level: Int!, $number: Int!) {
		unit(level: $level, number: $number) {
			reportTemplates {
				today
				earliestStart
				minimumLengthDays
				templates {
					templateKey
					metrics {
						key
						numbers
						startingNumbers
					}
					charts {
						key
						settings
						columns
					}
				}
			}
		}
	}
`);

export const createReportMutation = graphql(`
	mutation CreateReport($unit: UnitKey!, $report: NewReport!) {
		createReport(unit: $unit, report: $report) {
			report {
				id
			}
			refusal {
				reason
				earliestStart
			}
		}
	}
`);

export const editReportMutation = graphql(`
	mutation EditReport($unit: UnitKey!, $id: Int!, $edit: ReportEdit!) {
		editReport(unit: $unit, id: $id, edit: $edit) {
			report {
				...ReportContent
			}
			refusal {
				reason
				earliestStart
			}
		}
	}
`);

export const deleteReportMutation = graphql(`
	mutation DeleteReport($unit: UnitKey!, $id: Int!) {
		deleteReport(unit: $unit, id: $id) {
			refusal {
				reason
				earliestStart
			}
		}
	}
`);
