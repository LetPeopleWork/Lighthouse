import { graphql } from "../../generated";

export const reportNotesQuery = graphql(`
	query ReportNotes($level: Int!, $number: Int!, $id: Int!) {
		unit(level: $level, number: $number) {
			report(id: $id) {
				report {
					notes {
						...ReportNoteContent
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

export const reportNoteContent = graphql(`
	fragment ReportNoteContent on ReportNote {
		id
		text
		createdOn
		lastEditedOn
		authorDisplayName
		canModify
	}
`);

export const addReportNoteMutation = graphql(`
	mutation AddReportNote($unit: UnitKey!, $reportId: Int!, $text: String!) {
		addReportNote(unit: $unit, reportId: $reportId, text: $text) {
			note {
				...ReportNoteContent
			}
			refusal {
				reason
				earliestStart
			}
		}
	}
`);

export const editReportNoteMutation = graphql(`
	mutation EditReportNote($unit: UnitKey!, $reportId: Int!, $noteId: Int!, $text: String!) {
		editReportNote(unit: $unit, reportId: $reportId, noteId: $noteId, text: $text) {
			note {
				...ReportNoteContent
			}
			refusal {
				reason
				earliestStart
			}
		}
	}
`);

export const deleteReportNoteMutation = graphql(`
	mutation DeleteReportNote($unit: UnitKey!, $reportId: Int!, $noteId: Int!) {
		deleteReportNote(unit: $unit, reportId: $reportId, noteId: $noteId) {
			refusal {
				reason
				earliestStart
			}
		}
	}
`);
