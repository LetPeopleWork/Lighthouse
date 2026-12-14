import type React from "react";
import { lazy } from "react";
import { Navigate, useParams } from "react-router";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import {
	isUpperLevel,
	levelOfAddress,
} from "../../../models/Units/unitAddress";

const EditTeam = lazy(() => import("../../Teams/Edit/EditTeam"));
const EditPortfolio = lazy(() => import("../../Portfolios/Edit/EditPortfolio"));

/** The page that creates a unit of the level in the address. */
const UnitCreate: React.FC = () => {
	const { level } = useParams<{ level: string }>();

	const levelInAddress = levelOfAddress(level);

	if (levelInAddress === TEAM_LEVEL) {
		return <EditTeam />;
	}

	if (levelInAddress !== undefined && isUpperLevel(levelInAddress)) {
		return <EditPortfolio />;
	}

	return <Navigate to="/" replace />;
};

export default UnitCreate;
