import { Alert } from "@mui/material";
import { useQueryClient } from "@tanstack/react-query";
import type React from "react";
import { useContext, useState } from "react";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	type IReport,
	type IReportOwner,
	thenAndNowReportIn,
} from "../models/Report";
import {
	ALL_REPORTS_QUERY_KEY,
	reportQueryKeyOf,
	reportsQueryKeyOf,
} from "./reportOwner";
import { isAReadNotAllowed } from "./reportReadFailures";
import ReportWizard from "./wizard/ReportWizard";
import {
	COULD_NOT_LOAD_REPORT,
	NO_ACCESS_TO_REPORT,
	NO_LONGER_EXISTS,
} from "./wizard/reportRefusalCopy";

export interface ReportEditing {
	/** Reads the report, then opens Edit report on it; a second press while it is being read does nothing. */
	ask: (report: { id: number }, forOwner?: IReportOwner) => void;
	/** The report being read before its edit can open, if any. */
	readingId: number | undefined;
	/** The edit wizard, or what went wrong reading the report for it. */
	element: React.ReactNode;
}

const isNotFound = (error: unknown): boolean =>
	error instanceof ApiError && error.code === 404;

/**
 * Editing one of an owner's reports from somewhere that only knows which report it is. The report is read
 * afresh first, since an edit is saved over the report as it was read; one that is gone is forgotten and the
 * owner's list read again.
 */
export const useReportEditing = (
	owner: IReportOwner | undefined,
): ReportEditing => {
	const { reportsApi } = useContext(ApiServiceContext);
	const queryClient = useQueryClient();
	const [readingId, setReadingId] = useState<number | undefined>();
	const [editing, setEditing] = useState<{
		report: IReport;
		owner: IReportOwner;
	} | null>(null);
	const [failure, setFailure] = useState<string | undefined>();

	const read = async (reportOwner: IReportOwner, reportId: number) => {
		const queryKey = reportQueryKeyOf(reportOwner, reportId);
		try {
			const answer = await queryClient.query({
				queryKey,
				queryFn: () => reportsApi.getReport(reportOwner, reportId),
			});
			const report = thenAndNowReportIn(answer);
			if (report === undefined) {
				setFailure(COULD_NOT_LOAD_REPORT);
				return;
			}
			setEditing({ report, owner: reportOwner });
		} catch (error) {
			if (isAReadNotAllowed(error)) {
				setFailure(NO_ACCESS_TO_REPORT);
				return;
			}
			if (!isNotFound(error)) {
				setFailure(COULD_NOT_LOAD_REPORT);
				return;
			}
			setFailure(NO_LONGER_EXISTS);
			queryClient.removeQueries({ queryKey, exact: true });
			await Promise.all([
				queryClient.invalidateQueries({
					queryKey: reportsQueryKeyOf(reportOwner),
				}),
				queryClient.invalidateQueries({ queryKey: ALL_REPORTS_QUERY_KEY }),
			]);
		} finally {
			setReadingId(undefined);
		}
	};

	const ask = (report: { id: number }, forOwner = owner) => {
		if (forOwner === undefined || readingId !== undefined) {
			return;
		}
		setFailure(undefined);
		setReadingId(report.id);
		read(forOwner, report.id).catch(() => undefined);
	};

	const failureAlert =
		failure === undefined ? null : (
			<Alert severity="error" onClose={() => setFailure(undefined)}>
				{failure}
			</Alert>
		);

	const element =
		editing === null ? (
			failureAlert
		) : (
			<ReportWizard
				owner={editing.owner}
				editing={editing.report}
				onClose={() => setEditing(null)}
			/>
		);

	return { ask, readingId, element };
};
