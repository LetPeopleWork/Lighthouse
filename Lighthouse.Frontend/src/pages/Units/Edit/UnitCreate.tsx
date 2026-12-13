import type React from "react";
import { lazy } from "react";
import { Navigate, useParams } from "react-router";
import { PORTFOLIO_LEVEL, TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import { levelOfAddress } from "../../../models/Units/unitAddress";

const EditTeam = lazy(() => import("../../Teams/Edit/EditTeam"));
const EditPortfolio = lazy(() => import("../../Portfolios/Edit/EditPortfolio"));

/** The page that creates a unit of the level in the address. */
const UnitCreate: React.FC = () => {
	const { level } = useParams<{ level: string }>();

	switch (levelOfAddress(level)) {
		case TEAM_LEVEL:
			return <EditTeam />;
		case PORTFOLIO_LEVEL:
			return <EditPortfolio />;
		default:
			return <Navigate to="/" replace />;
	}
};

export default UnitCreate;
