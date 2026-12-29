import { Box } from "@mui/material";
import type React from "react";
import { useCallback, useEffect, useMemo, useState } from "react";
import { bundleLookOf, keyOf, type LooksByReport } from "./bundleLook";
import type { PrintedReport } from "./bundleState";
import { withTheCredit } from "./CreditFooter";
import type { PrintContentEffects } from "./printContentEffects";
import type { PrintPageLook } from "./printPageLook";
import type { PrintReadPort } from "./printReadPort";
import type { PrintTerms } from "./printTerms";
import ReportPrintContent from "./ReportPrintContent";

/** The name the PDF of several reports is offered under. */
const SEVERAL_REPORTS_TITLE = "Lighthouse reports";

const ON_A_PAGE_OF_ITS_OWN = { breakBefore: "page" };

interface PartProps {
	readonly partKey: string;
	readonly look: PrintPageLook;
	readonly tell: (partKey: string, look: PrintPageLook) => void;
	readonly children: React.ReactNode;
}

/** Passes on where one report stands once it has drawn, since the bundle cannot be changed while a report draws. */
const Part: React.FC<PartProps> = ({ partKey, look, tell, children }) => {
	const { state, failure, sectionCount } = look;
	const { message, retry, failedSections } = failure;
	useEffect(() => {
		tell(partKey, {
			state,
			failure: { message, retry, failedSections },
			sectionCount,
		});
	}, [partKey, state, message, retry, failedSections, sectionCount, tell]);
	return <>{children}</>;
};

interface ReportPrintBundleProps {
	readonly reports: readonly PrintedReport[];
	readonly reads: PrintReadPort;
	readonly terms: PrintTerms;
	readonly effects: PrintContentEffects;
	readonly timedOut?: boolean;
	/** Whether nobody sees the reports being drawn. */
	readonly unseen?: boolean;
	/** The one sheet every report is drawn on, told where the whole PDF stands. */
	readonly renderSheet: (
		look: PrintPageLook,
		reports: React.ReactNode,
	) => React.ReactNode;
}

/**
 * Several reports as one document, in the given order, each from a page of its own with its own running line, and
 * one credit for the whole document. A single report keeps its own title; several share one, so the PDF is not named after whichever drew last.
 */
const ReportPrintBundle: React.FC<ReportPrintBundleProps> = ({
	reports,
	reads,
	terms,
	effects,
	timedOut = false,
	unseen = false,
	renderSheet,
}) => {
	const [looks, setLooks] = useState<LooksByReport>({});
	const several = reports.length > 1;
	const { setTitle } = effects;
	const contentEffects: PrintContentEffects = useMemo(
		() => (several ? { ...effects, setTitle: () => () => undefined } : effects),
		[several, effects],
	);

	useEffect(() => {
		if (several) return setTitle(SEVERAL_REPORTS_TITLE);
	}, [several, setTitle]);

	const tell = useCallback(
		(partKey: string, look: PrintPageLook) =>
			setLooks((current) => ({ ...current, [partKey]: look })),
		[],
	);

	const drawn = reports.map((report, index) => {
		const key = keyOf(report);
		return (
			<Box key={key} sx={index === 0 ? undefined : ON_A_PAGE_OF_ITS_OWN}>
				<ReportPrintContent
					owner={report.owner}
					reportId={report.reportId}
					reads={reads}
					terms={terms}
					effects={contentEffects}
					timedOut={timedOut}
					unseen={unseen}
					renderSheet={(look, drawnReport) => (
						<Part partKey={key} look={look} tell={tell}>
							{drawnReport}
						</Part>
					)}
				/>
			</Box>
		);
	});

	// Kept while nothing it is made of changes, so the failure it carries is the same object from one drawing to the next.
	const look = useMemo(() => bundleLookOf(reports, looks), [reports, looks]);

	return renderSheet(look, withTheCredit(look, drawn));
};

export default ReportPrintBundle;
