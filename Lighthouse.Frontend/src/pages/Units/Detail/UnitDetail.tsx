import type React from "react";
import { Navigate, useParams } from "react-router";
import { PORTFOLIO_LEVEL, TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import { levelOfAddress } from "../../../models/Units/unitAddress";
import PortfolioDetail from "../../Portfolios/Detail/PortfolioDetail";
import TeamDetail from "../../Teams/Detail/TeamDetail";

/** The page of one unit: the level in the address says which parts it is made of. */
const UnitDetail: React.FC = () => {
	const { level } = useParams<{ level: string }>();

	switch (levelOfAddress(level)) {
		case TEAM_LEVEL:
			return <TeamDetail />;
		case PORTFOLIO_LEVEL:
			return <PortfolioDetail />;
		default:
			return <Navigate to="/" replace />;
	}
};

export default UnitDetail;
