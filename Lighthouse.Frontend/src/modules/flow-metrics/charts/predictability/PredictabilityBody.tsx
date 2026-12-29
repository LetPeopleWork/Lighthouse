import { Box, Card, CardContent, Typography } from "@mui/material";
import type { ReactNode } from "react";
import PredictabilityScore from "../../../../components/Common/Charts/PredictabilityScore";
import { useChartHeading } from "../../../../hooks/useChartHeading";
import type { IForecastPredictabilityScore } from "../../../../models/Forecasts/ForecastPredictabilityScore";

type PredictabilityBodyProps = {
	readonly data: IForecastPredictabilityScore;
	readonly filterToggle: ReactNode;
};

const PredictabilityBody = ({
	data,
	filterToggle,
}: PredictabilityBodyProps) => {
	const heading = useChartHeading("predictabilityScoreDetails");
	return (
		<Card sx={{ p: 2, borderRadius: 2, height: "100%" }}>
			<CardContent
				sx={{ height: "100%", display: "flex", flexDirection: "column" }}
			>
				<Box
					sx={{
						display: "flex",
						flexDirection: "row",
						justifyContent: "space-between",
						alignItems: "center",
						mb: 2,
					}}
				>
					<Typography variant="h6">{heading}</Typography>
					{filterToggle}
				</Box>
				<Box sx={{ flex: 1, width: "100%" }}>
					<PredictabilityScore data={data} title="" />
				</Box>
			</CardContent>
		</Card>
	);
};

export default PredictabilityBody;
