import { Box, Button, Stack } from "@mui/material";
import type React from "react";
import { useContext, useState } from "react";
import { Link as RouterLink, useNavigate } from "react-router";
import { WidgetBody } from "../../../pages/Common/MetricsView/WidgetShell";
import { queryStatusOf } from "../../../pages/Common/MetricsView/widgetStatus";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { reportFailedNavigation } from "../../../utils/navigation";
import type { IReportOwner, OpenedReport } from "../models/Report";
import ReportContent from "./ReportContent";
import ReportNotes from "./ReportNotes";
import { reportsPathOf } from "./reportOwner";
import ThenAndNowHeader from "./ThenAndNowHeader";
import { useMayEditReports } from "./useMayEditReports";
import { useReportDeletion } from "./useReportDeletion";
import { useReportOpenedReporter } from "./useReportOpenedReporter";
import { useReportPdfExport } from "./useReportPdfExport";
import { useReportRead } from "./useReportRead";
import ReportWizard from "./wizard/ReportWizard";
import {
	COULD_NOT_LOAD_REPORT,
	finalFailureOf,
} from "./wizard/reportRefusalCopy";
import { isEditable, isExportable } from "./wizard/reportTypes";

const LOADING = "Loading report…";
const BODY_MIN_HEIGHT = 120;

const isPrintable = (report: OpenedReport | undefined): boolean =>
	report !== undefined && isExportable(report.templateKey);

const editableIn = (
	report: OpenedReport | undefined,
): OpenedReport | undefined =>
	report !== undefined && isEditable(report.templateKey) ? report : undefined;

interface ReportViewProps {
	owner: IReportOwner;
	reportId: number;
}

const ReportView: React.FC<Readonly<ReportViewProps>> = ({
	owner,
	reportId,
}) => {
	const { reportsApi } = useContext(ApiServiceContext);
	const {
		data: report,
		isFetching,
		isError,
		error,
		refetch,
	} = useReportRead(owner, reportId, () =>
		reportsApi.getReport(owner, reportId),
	);

	useReportOpenedReporter(isError ? undefined : report);

	const reportsPath = reportsPathOf(owner);
	const navigate = useNavigate();
	const { isEditor } = useMayEditReports(owner);
	const deletion = useReportDeletion(owner, () =>
		reportFailedNavigation(navigate(reportsPath)),
	);
	const [editing, setEditing] = useState<OpenedReport | null>(null);
	const status = queryStatusOf(isFetching, isError);
	const finalFailure = finalFailureOf(error);
	const changeable = isEditor ? report : undefined;
	const editable = editableIn(changeable);
	const pdfExport = useReportPdfExport(owner);
	const exportWaiting = report === undefined && status === "loading";
	const mayExport = exportWaiting || (!isError && isPrintable(report));
	const exportThisReport = () => {
		// The button cannot be pressed until the report has arrived.
		if (report !== undefined) {
			pdfExport.exportPdf(report);
		}
	};

	return (
		<Stack spacing={2} data-report-status={status}>
			<ThenAndNowHeader
				reportsPath={reportsPath}
				name={report?.name}
				onExport={mayExport ? exportThisReport : undefined}
				exportWaiting={exportWaiting}
				exportPreparing={pdfExport.preparingId !== undefined}
				onEdit={editable && (() => setEditing(editable))}
				onDelete={changeable && (() => deletion.ask(changeable))}
			/>
			{report !== undefined && (
				<ReportNotes owner={owner} reportId={reportId} mayWrite={isEditor} />
			)}
			<Box
				aria-busy={status === "loading" ? "true" : undefined}
				sx={{
					display: "flex",
					flexDirection: "column",
					minHeight: BODY_MIN_HEIGHT,
				}}
			>
				<WidgetBody
					widgetKey="report"
					status={status}
					hasContentToDim={report !== undefined}
					loadingMessage={LOADING}
					failureMessage={finalFailure ?? COULD_NOT_LOAD_REPORT}
					onRetry={finalFailure === undefined ? () => refetch() : undefined}
				>
					{report !== undefined && <ReportContent report={report} />}
				</WidgetBody>
			</Box>
			{status === "error" && finalFailure !== undefined && (
				<Box>
					<Button component={RouterLink} to={reportsPath}>
						Back to Reports
					</Button>
				</Box>
			)}
			{deletion.dialog}
			{pdfExport.frame}
			{editing !== null && (
				<ReportWizard
					owner={owner}
					editing={editing}
					onClose={() => setEditing(null)}
				/>
			)}
		</Stack>
	);
};

export default ReportView;
