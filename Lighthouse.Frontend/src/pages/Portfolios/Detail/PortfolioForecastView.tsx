import { Grid } from "@mui/material";
import type React from "react";
import type { IUpperUnit } from "../../../models/Portfolio/Portfolio";
import UpperUnitFeatureList from "../../Units/Detail/UpperUnitFeatureList";

interface PortfolioForecastViewProps {
	portfolio: IUpperUnit;
}

const PortfolioForecastView: React.FC<PortfolioForecastViewProps> = ({
	portfolio,
}) => {
	return (
		<Grid container spacing={3}>
			<Grid size={{ xs: 12 }}>
				<UpperUnitFeatureList upperUnit={portfolio} />
			</Grid>
		</Grid>
	);
};

export default PortfolioForecastView;
