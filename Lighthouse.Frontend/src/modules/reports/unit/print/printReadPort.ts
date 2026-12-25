import type { IPortfolioService } from "../../../../services/Api/PortfolioService";
import type { ITeamService } from "../../../../services/Api/TeamService";
import type { IReportsApi } from "../../ReportsApi";

/** What the print page may ask the server: the report and its owner's name, and nothing that changes anything. */
export type PrintReadPort = Pick<IReportsApi, "getReport"> &
	Pick<ITeamService, "getTeam"> &
	Pick<IPortfolioService, "getPortfolio">;
