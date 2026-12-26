import { Paper, Typography } from "@mui/material";
import type React from "react";
import { Fragment } from "react";
import { useTerminology } from "../../../services/TerminologyContext";
import type {
	IReportMetric,
	IThenAndNow,
	ReportMetricKey,
} from "../models/Report";
import { ChangeMarkIcon, type ChangeMarkKind } from "./panels/ChangeMarkIcon";
import type { ChangeKind } from "./panels/changeSummary";
import { verdictColours, visuallyHidden } from "./panels/ThenNowLineParts";
import { ThenNowColumn, ThenNowColumns } from "./panels/ThenNowPanelFrame";
import { DASH } from "./panels/thenNowComparison";
import { changeGroupLinesOf, closedLineOf, windowLineOf } from "./summaryLines";

/** How each kind of change is marked. Only the mark is coloured; the word beside it carries the meaning. */
const CHANGE_KIND_LOOK: Record<
	ChangeKind,
	{ readonly mark: ChangeMarkKind; readonly colour: string }
> = {
	improved: { mark: "improved", colour: verdictColours.better },
	worse: { mark: "worse", colour: verdictColours.worse },
	mixed: { mark: "mixed", colour: verdictColours.neutral },
	unchanged: { mark: "none", colour: verdictColours.neutral },
};

/** Ends in a space so the summary reads as separate lines to a screen reader or anything else taking its text. */
const SummaryLine: React.FC<{ readonly text: string | null }> = ({ text }) =>
	text === null ? null : (
		<>
			<Typography component="div">{text}</Typography>{" "}
		</>
	);

/** The groups of the metrics that changed, each led by its mark; a dash when none compares. */
const SummaryChange: React.FC<{
	readonly thenAndNow: IThenAndNow;
	readonly shownMetricKeys: readonly ReportMetricKey[];
}> = ({ thenAndNow, shownMetricKeys }) => {
	const { getTerm } = useTerminology();
	const groups = changeGroupLinesOf(thenAndNow, shownMetricKeys, getTerm);
	if (groups.length === 0) return <SummaryLine text={DASH} />;
	return groups.map(({ kind, text }) => {
		const { mark, colour } = CHANGE_KIND_LOOK[kind];
		return (
			<Fragment key={kind}>
				<Typography component="div" data-change-kind={kind}>
					<ChangeMarkIcon kind={mark} colour={colour} /> {text}
				</Typography>{" "}
			</Fragment>
		);
	});
};

/**
 * Each side's window, its length and how many Work Items closed in it, so two windows of different lengths are not
 * misread, and which of the shown metrics changed, so a reader knows before the first panel.
 */
const ThenAndNowSummary: React.FC<{
	readonly thenAndNow: IThenAndNow;
	readonly shownMetricKeys: readonly ReportMetricKey[];
}> = ({ thenAndNow, shownMetricKeys }) => {
	const { getTerm } = useTerminology();
	const throughput: IReportMetric | null | undefined =
		thenAndNow.metrics.throughput;
	const cycleTime: IReportMetric | null | undefined =
		thenAndNow.metrics["cycle-time"];

	return (
		<Paper
			variant="outlined"
			data-report-summary
			sx={{ p: 2, width: "100%", position: "relative" }}
		>
			{/* Names the summary for anyone moving through the page by headings. */}
			<Typography component="h2" sx={visuallyHidden}>
				Summary
			</Typography>
			<ThenNowColumns count={3}>
				<ThenNowColumn data-summary-side="then" heading="Then" first>
					<SummaryLine text={windowLineOf(thenAndNow.thenWindow)} />
					<SummaryLine
						text={closedLineOf(throughput?.atThen, cycleTime?.atThen, getTerm)}
					/>
				</ThenNowColumn>
				<ThenNowColumn data-summary-side="now" heading="Now" first={false}>
					<SummaryLine text={windowLineOf(thenAndNow.nowWindow)} />
					<SummaryLine
						text={closedLineOf(throughput?.atNow, cycleTime?.atNow, getTerm)}
					/>
				</ThenNowColumn>
				<ThenNowColumn
					data-summary-side="change"
					heading="Change"
					first={false}
				>
					<SummaryChange
						thenAndNow={thenAndNow}
						shownMetricKeys={shownMetricKeys}
					/>
				</ThenNowColumn>
			</ThenNowColumns>
		</Paper>
	);
};

export default ThenAndNowSummary;
