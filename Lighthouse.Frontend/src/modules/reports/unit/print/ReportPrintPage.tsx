import type React from "react";
import { useParams } from "react-router";
import type { IReportOwner } from "../../models/Report";
import { reportsPathOf } from "../reportOwner";
import { withTheCredit } from "./CreditFooter";
import PrintSheet from "./PrintSheet";
import type { PrintContentEffects } from "./printContentEffects";
import type { PrintReadPort } from "./printReadPort";
import type { PrintTerms } from "./printTerms";
import ReportPrintContent from "./ReportPrintContent";

interface ReportPrintPageProps {
	readonly ownerLevel: IReportOwner["level"];
	readonly reads: PrintReadPort;
	readonly terms: PrintTerms;
	readonly effects: PrintContentEffects;
}

/**
 * The print page of a report, opened by its address: the report on its sheet, and the way to the owner's Reports
 * list. It never asks for the print dialog, because Export PDF prints from a hidden frame on the reader's own page,
 * and nothing sends a reader here.
 */
const ReportPrintPage: React.FC<ReportPrintPageProps> = ({
	ownerLevel,
	reads,
	terms,
	effects,
}) => {
	const params = useParams();
	const owner: IReportOwner = { level: ownerLevel, id: Number(params.id) };
	const reportsPath = reportsPathOf(owner);

	return (
		<ReportPrintContent
			owner={owner}
			reportId={Number(params.reportId)}
			reads={reads}
			terms={terms}
			effects={effects}
			renderSheet={(look, report) => (
				<PrintSheet ready={look.state === "ready"} reportsPath={reportsPath}>
					{withTheCredit(look, report)}
				</PrintSheet>
			)}
		/>
	);
};

export default ReportPrintPage;
