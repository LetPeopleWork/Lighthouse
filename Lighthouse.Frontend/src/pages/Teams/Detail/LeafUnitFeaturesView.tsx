import { Grid } from "@mui/material";
import type React from "react";
import type { Team } from "../../../models/Team/Team";
import LeafUnitFeatureList from "./LeafUnitFeatureList";

interface LeafUnitFeaturesViewProps {
	leafUnit: Team;
}

const LeafUnitFeaturesView: React.FC<LeafUnitFeaturesViewProps> = ({
	leafUnit,
}) => {
	return (
		<Grid container spacing={3}>
			<Grid size={{ xs: 12 }}>
				<LeafUnitFeatureList leafUnit={leafUnit} />
			</Grid>
		</Grid>
	);
};

export default LeafUnitFeaturesView;
