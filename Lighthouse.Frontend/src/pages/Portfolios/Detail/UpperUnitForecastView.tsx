import { Grid } from "@mui/material";
import type React from "react";
import type { IUpperUnit } from "../../../models/Portfolio/Portfolio";
import UpperUnitFeatureList from "../../Units/Detail/UpperUnitFeatureList";

interface UpperUnitForecastViewProps {
	upperUnit: IUpperUnit;
	unitLevel?: number;
}

const UpperUnitForecastView: React.FC<UpperUnitForecastViewProps> = ({
	upperUnit,
	unitLevel,
}) => {
	return (
		<Grid container spacing={3}>
			<Grid size={{ xs: 12 }}>
				<UpperUnitFeatureList upperUnit={upperUnit} unitLevel={unitLevel} />
			</Grid>
		</Grid>
	);
};

export default UpperUnitForecastView;
