import type React from "react";
import { lazy } from "react";
import { Navigate, useParams } from "react-router";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import {
	isUpperLevel,
	levelOfAddress,
} from "../../../models/Units/unitAddress";

const LeafUnitDetail = lazy(() => import("../../Teams/Detail/LeafUnitDetail"));
const UpperUnitDetail = lazy(
	() => import("../../Portfolios/Detail/UpperUnitDetail"),
);

/** The page of one unit: the level in the address says which parts it is made of. */
const UnitDetail: React.FC = () => {
	const { level } = useParams<{ level: string }>();

	const levelInAddress = levelOfAddress(level);

	if (levelInAddress === TEAM_LEVEL) {
		return <LeafUnitDetail />;
	}

	if (levelInAddress !== undefined && isUpperLevel(levelInAddress)) {
		return <UpperUnitDetail />;
	}

	return <Navigate to="/" replace />;
};

export default UnitDetail;
