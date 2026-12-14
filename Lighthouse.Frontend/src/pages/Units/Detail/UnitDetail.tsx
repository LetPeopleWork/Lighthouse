import type React from "react";
import { lazy } from "react";
import { Navigate, useParams } from "react-router";
import { PORTFOLIO_LEVEL, TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import { levelOfAddress } from "../../../models/Units/unitAddress";

const LeafUnitDetail = lazy(() => import("../../Teams/Detail/LeafUnitDetail"));
const UpperUnitDetail = lazy(
	() => import("../../Portfolios/Detail/UpperUnitDetail"),
);

/** The page of one unit: the level in the address says which parts it is made of. */
const UnitDetail: React.FC = () => {
	const { level } = useParams<{ level: string }>();

	switch (levelOfAddress(level)) {
		case TEAM_LEVEL:
			return <LeafUnitDetail />;
		case PORTFOLIO_LEVEL:
			return <UpperUnitDetail />;
		default:
			return <Navigate to="/" replace />;
	}
};

export default UnitDetail;
