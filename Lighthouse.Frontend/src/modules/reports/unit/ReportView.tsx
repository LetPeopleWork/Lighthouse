import { Box, Button, Stack } from "@mui/material";
import type React from "react";
import { useContext, useState } from "react";
import { Link as RouterLink, useNavigate } from "react-router";
import { WidgetBody } from "../../../pages/Common/MetricsView/WidgetShell";
import { queryStatusOf } from "../../../pages/Common/MetricsView/widgetStatus";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { reportFailedNavigation } from "../../../utils/navigation";
import type { IReportOwner, OpenedReport } from "../models/Report";
import { exportOfferOf } from "./exportOffer";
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

const LOADING = "Loading report…";
const BODY_MIN_HEIGHT = 120;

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
	const pdfExport = useReportPdfExport(owner);
	const exportOffer = exportOfferOf({ report, isFetching, isError });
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
				onExport={exportOffer === "none" ? undefined : exportThisReport}
				exportWaiting={exportOffer === "waiting"}
				exportPreparing={pdfExport.preparingId !== undefined}
				onEdit={changeable && (() => setEditing(changeable))}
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
