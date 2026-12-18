import { Container } from "@mui/material";
import type React from "react";
import { useParams } from "react-router";
import { upperLevelOfAddress } from "../../../models/Units/unitAddress";
import UpperUnitOnItsLevel from "./UpperUnitOnItsLevel";
import UpperUnitUnavailable from "./UpperUnitUnavailable";

/** An address that names no level above the Teams finds no upper unit, and is shown as one that is not there. */
const UpperUnitDetail: React.FC = () => {
	const { level } = useParams<{ level?: string }>();
	const unitLevel = upperLevelOfAddress(level);
	if (unitLevel === undefined) {
		return (
			<Container maxWidth={false}>
				<UpperUnitUnavailable />
			</Container>
		);
	}

	return <UpperUnitOnItsLevel unitLevel={unitLevel} />;
};

export default UpperUnitDetail;
