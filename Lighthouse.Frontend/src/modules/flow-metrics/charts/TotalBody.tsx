import { Card, CardContent, Typography, useTheme } from "@mui/material";
import type { MetricTotal } from "../reads/metricTotal";

type TotalBodyProps = {
	readonly title: string;
	readonly testId: string;
	readonly data: Pick<MetricTotal, "total" | "dailyAverage">;
};

/** One number over the range, and what it comes to per day. */
const TotalBody = ({ title, testId, data }: TotalBodyProps) => {
	const theme = useTheme();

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
					{title}
				</Typography>

				<Typography
					variant="h3"
					data-testid={`${testId}-total`}
					sx={{ color: theme.palette.primary.main, fontWeight: "bold" }}
				>
					{data.total}
				</Typography>

				<Typography
					variant="body2"
					color="text.secondary"
					data-testid={`${testId}-average`}
					sx={{ mt: 0.5 }}
				>
					{data.dailyAverage.toFixed(1)} / day
				</Typography>
			</CardContent>
		</Card>
	);
};

export default TotalBody;
