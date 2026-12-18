import { Grid } from "@mui/material";
import type React from "react";
import type { Team } from "../../../models/Team/Team";
import LeafUnitFeatureList from "./LeafUnitFeatureList";

interface TeamFeaturesViewProps {
	team: Team;
}

const TeamFeaturesView: React.FC<TeamFeaturesViewProps> = ({ team }) => {
	return (
		<Grid container spacing={3}>
			<Grid size={{ xs: 12 }}>
				<LeafUnitFeatureList team={team} />
			</Grid>
		</Grid>
	);
};

export default TeamFeaturesView;
