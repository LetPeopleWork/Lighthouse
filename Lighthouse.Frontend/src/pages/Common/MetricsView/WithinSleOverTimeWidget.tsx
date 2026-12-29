import {
	Box,
	Card,
	CardContent,
	ToggleButton,
	ToggleButtonGroup,
	Typography,
	useTheme,
} from "@mui/material";
import { LineChart } from "@mui/x-charts";
import type React from "react";
import ShownChoice from "../../../components/Common/Charts/ShownChoice";
import { useChartHeading } from "../../../hooks/useChartHeading";
import { minimumClosedOf } from "../../../models/Metrics/WithinSleMinimumClosed";
import type {
	IWithinSleOverTime,
	WithinSleHorizon,
} from "../../../models/Metrics/WithinSleOverTime";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { OVER_TIME_EMPTY_COPY } from "./overTimeEmptyState";
import { FilledInDaysContext, WithinSleShareMark } from "./WithinSleShareMark";
import { withinSleLinesOf } from "./withinSleLines";

interface WithinSleOverTimeWidgetProps {
	/** null while the selected horizon is on its way. */
	answer: IWithinSleOverTime | null;
	horizon: WithinSleHorizon;
	/** Without it there is no selector to draw. */
	onHorizonChange?: (horizon: WithinSleHorizon) => void;
}

const HORIZONS: readonly WithinSleHorizon[] = [30, 60, 90];

const WithinSleOverTimeWidget: React.FC<WithinSleOverTimeWidgetProps> = ({
	answer,
	horizon,
	onHorizonChange,
}) => {
	const theme = useTheme();
	const { getTerm } = useTerminology();
	const heading = useChartHeading("withinSleOverTime");
	const sle = getTerm(TERMINOLOGY_KEYS.SLE);
	const workItems = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);
	const reportUsage = useUsageDataReporter();

	const switchTo = (next: WithinSleHorizon) => {
		if (next === horizon) return;
		onHorizonChange?.(next);
		reportUsage({ name: UsageDataEventName.WithinSleHorizonSwitched });
	};

	const days = answer?.days ?? [];
	const lines = withinSleLinesOf(days);
	const anyTooFew = days.some((day) => day.verdict === "TooFew");
	const anyFilledIn = lines.filledIn.some(Boolean);

	const sentence = (text: string) => (
		<Typography
			variant="body2"
			color="text.secondary"
			sx={{ py: 4, textAlign: "center" }}
		>
			{text}
		</Typography>
	);

	const body = () => {
		if (answer === null) return null;
		if (answer.currentSlePercentile === null) {
			return sentence(
				`No ${sle} set — define one in settings to see how many ${workItems} finish within it over time`,
			);
		}
		if (lines.dates.length === 0) return sentence(OVER_TIME_EMPTY_COPY);
		return (
			<>
				<Box sx={{ flex: 1, minHeight: 0 }}>
					<FilledInDaysContext value={lines.filledIn}>
						<LineChart
							style={{ height: "100%", width: "100%" }}
							xAxis={[{ data: lines.dates, scaleType: "point", label: "Date" }]}
							yAxis={[{ min: 0, max: 100, label: `Within ${sle} (%)` }]}
							series={[
								{
									label: `Within ${sle}`,
									data: lines.share,
									color: theme.palette.primary.main,
									showMark: true,
								},
								{
									label: "Target",
									data: lines.target,
									color: theme.palette.text.secondary,
									curve: "stepAfter",
									showMark: false,
								},
							]}
							slots={{ mark: WithinSleShareMark }}
						/>
					</FilledInDaysContext>
				</Box>
				{anyFilledIn && (
					<Typography variant="caption" color="text.secondary">
						{`○ filled in from history (measured against today's ${sle})`}
					</Typography>
				)}
				{anyTooFew && (
					<Typography variant="caption" color="text.secondary">
						{`No point is drawn on a day with fewer than ${minimumClosedOf(answer)} closed ${workItems}.`}
					</Typography>
				)}
			</>
		);
	};

	return (
		<Card sx={{ p: 2, borderRadius: 2, height: "100%" }}>
			<CardContent
				sx={{ height: "100%", display: "flex", flexDirection: "column" }}
			>
				<Box
					sx={{
						display: "flex",
						justifyContent: "space-between",
						alignItems: "center",
						gap: 1,
						flexWrap: "wrap",
					}}
				>
					<Typography variant="h6">{heading}</Typography>
					{onHorizonChange ? (
						<ToggleButtonGroup
							size="small"
							exclusive
							value={horizon}
							aria-label={`Within ${sle} horizon`}
						>
							{HORIZONS.map((horizonDays) => (
								<ToggleButton
									key={horizonDays}
									size="small"
									value={horizonDays}
									selected={horizon === horizonDays}
									onClick={() => switchTo(horizonDays)}
								>
									{`${horizonDays} days`}
								</ToggleButton>
							))}
						</ToggleButtonGroup>
					) : (
						<ShownChoice>{`${horizon} days`}</ShownChoice>
					)}
				</Box>
				{body()}
			</CardContent>
		</Card>
	);
};

export default WithinSleOverTimeWidget;
