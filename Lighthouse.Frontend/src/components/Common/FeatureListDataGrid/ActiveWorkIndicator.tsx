import EngineeringIcon from "@mui/icons-material/Engineering";
import HourglassEmptyIcon from "@mui/icons-material/HourglassEmpty";
import { IconButton, Tooltip, Typography } from "@mui/material";
import React from "react";
import { Link } from "react-router";
import type { IEntityReference } from "../../../models/EntityReference";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { unitAddress } from "../../../models/Units/unitAddress";
import { useTerminology } from "../../../services/TerminologyContext";

type ActiveWorkIndicatorProps = {
	/** The Teams at work on the item that the reader may see. */
	teams: IEntityReference[];
	/** Whether a Team the reader may not see is at work on the item, so it is active even with no Team to name. */
	activeThroughUnreadableTeams?: boolean;
};

// The tooltip is dark in the light theme and light in the dark one, so a link in the theme's own colour can vanish
// on it: the link takes the tooltip's text colour and keeps its underline to still read as a link.
const TeamLinksList: React.FC<{ teams: IEntityReference[] }> = ({ teams }) => (
	<>
		{teams.map((team, index) => (
			<React.Fragment key={team.id}>
				{index > 0 && ", "}
				<Typography
					component={Link}
					to={unitAddress(TEAM_LEVEL, team.id)}
					variant="body2"
					sx={{
						color: "inherit",
						textDecoration: "underline",
						fontWeight: 500,
					}}
				>
					{team.name}
				</Typography>
			</React.Fragment>
		))}
	</>
);

const ActiveWorkIndicator: React.FC<ActiveWorkIndicatorProps> = ({
	teams,
	activeThroughUnreadableTeams = false,
}) => {
	const { getTerm } = useTerminology();
	const itemTerm = getTerm(TERMINOLOGY_KEYS.FEATURE);
	const teamsTerm = getTerm(TERMINOLOGY_KEYS.TEAMS);
	const beingWorkedOn = `This ${itemTerm} is actively being worked on`;

	if (teams.length === 0 && !activeThroughUnreadableTeams) {
		return (
			<Tooltip
				title={`No ${teamsTerm} are currently working on this ${itemTerm}`}
			>
				<IconButton
					size="small"
					sx={{ ml: 1 }}
					aria-label="No active work in progress"
					data-testid="no-active-work"
				>
					<HourglassEmptyIcon />
				</IconButton>
			</Tooltip>
		);
	}

	return (
		<Tooltip
			title={
				teams.length === 0 ? (
					`${beingWorkedOn}.`
				) : (
					<div>
						{beingWorkedOn} by: <TeamLinksList teams={teams} />
					</div>
				)
			}
		>
			<IconButton
				size="small"
				sx={{ ml: 1 }}
				aria-label={beingWorkedOn}
				data-testid="active-work-indicator"
			>
				<EngineeringIcon />
			</IconButton>
		</Tooltip>
	);
};

export default ActiveWorkIndicator;
