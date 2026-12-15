import { Grid } from "@mui/material";
import type React from "react";
import type { IUpperUnit } from "../../../models/Portfolio/Portfolio";
import UpperUnitFeatureList from "../../Units/Detail/UpperUnitFeatureList";

interface UpperUnitForecastViewProps {
	upperUnit: IUpperUnit;
}

const UpperUnitForecastView: React.FC<UpperUnitForecastViewProps> = ({
	upperUnit,
}) => {
	return (
		<Grid container spacing={3}>
			<Grid size={{ xs: 12 }}>
				<UpperUnitFeatureList upperUnit={upperUnit} />
			</Grid>
		</Grid>
	);
};

export default UpperUnitForecastView;
