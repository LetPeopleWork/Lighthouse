import type { IUnitService } from "../../../../services/Api/UnitService";
import type { IReportsApi } from "../../ReportsApi";

/** What the print page may ask the server: the report, its notes and its owner's name, and nothing that changes anything. */
export type PrintReadPort = Pick<IReportsApi, "getReport" | "getNotes"> &
	Pick<IUnitService, "getUnit">;
