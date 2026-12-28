import { Card, CardContent, Typography, useTheme } from "@mui/material";
import type React from "react";
import type { IWithinSleInfo } from "../../../../models/Metrics/WithinSleInfo";
import { minimumClosedOf } from "../../../../models/Metrics/WithinSleMinimumClosed";
import { computeWithinSleRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";

interface WithinSleBodyProps {
	readonly info: IWithinSleInfo;
}

const WithinSleBody: React.FC<WithinSleBodyProps> = ({ info }) => {
	const theme = useTheme();
	const terms = useRagTerms();
	const { workItems, sle } = terms;
	const status =
		info.verdict === "Measured"
			? computeWithinSleRag(info, terms).ragStatus
			: "none";
	const statusColours = {
		green: theme.palette.success.main,
		amber: theme.palette.warning.main,
		red: theme.palette.error.main,
		none: theme.palette.primary.main,
	};

	return (
		<Card sx={{ borderRadius: 2, height: "100%", width: "100%" }}>
			<CardContent
				sx={{
					display: "flex",
					flexDirection: "column",
					alignItems: "center",
					justifyContent: "center",
					height: "100%",
					p: 2,
				}}
			>
				<Typography variant="h6" gutterBottom sx={{ textAlign: "center" }}>
					Within {sle}
				</Typography>

				{info.verdict === "Measured" && (
					<>
						<Typography
							variant="h4"
							data-testid="within-sle-share"
							data-rag={status}
							sx={{ color: statusColours[status], fontWeight: "bold" }}
						>
							{`${info.sharePercent} % (${info.withinCount} / ${info.closedCount})`}
						</Typography>
						<Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
							{`of ${workItems} closed within ${info.sleDays} days or less`}
						</Typography>
						<Typography variant="body2" color="text.secondary">
							{`Target ${info.slePercentile} %`}
						</Typography>
					</>
				)}

				{info.verdict === "NoSle" && (
					<Typography variant="body2" color="text.secondary">
						{`No ${sle} set — define one in settings to see how many ${workItems} finish within it`}
					</Typography>
				)}

				{info.verdict === "TooFew" && (
					<Typography variant="body2" color="text.secondary">
						{`${info.closedCount} ${workItems} closed — too few to judge (needs at least ${minimumClosedOf(info)})`}
					</Typography>
				)}
			</CardContent>
		</Card>
	);
};

export default WithinSleBody;
