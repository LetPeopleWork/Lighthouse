import { Grid } from "@mui/material";
import type React from "react";
import type { IPortfolio } from "../../../models/Portfolio/Portfolio";
import UpperUnitFeatureList from "./UpperUnitFeatureList";

interface PortfolioForecastViewProps {
	portfolio: IPortfolio;
}

const PortfolioForecastView: React.FC<PortfolioForecastViewProps> = ({
	portfolio,
}) => {
	return (
		<Grid container spacing={3}>
			<Grid size={{ xs: 12 }}>
				<UpperUnitFeatureList portfolio={portfolio} />
			</Grid>
		</Grid>
	);
};

export default PortfolioForecastView;
