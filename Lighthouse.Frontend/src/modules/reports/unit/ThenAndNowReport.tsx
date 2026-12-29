import { Stack } from "@mui/material";
import type React from "react";
import type { IReport } from "../models/Report";
import ReportPanels from "./panels/ReportPanels";
import ThenAndNowSummary from "./ThenAndNowSummary";

/** What a Then & Now report shows on its page: the summary of both windows, then a panel per shown metric. */
const ThenAndNowReport: React.FC<{ readonly report: IReport }> = ({
	report,
}) => (
	<Stack spacing={2}>
		<ThenAndNowSummary report={report} />
		<ReportPanels report={report} />
	</Stack>
);

export default ThenAndNowReport;
