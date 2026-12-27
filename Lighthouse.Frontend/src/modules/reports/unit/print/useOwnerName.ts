import { useQuery } from "@tanstack/react-query";
import type { IReportOwner } from "../../models/Report";
import type { PrintReadPort } from "./printReadPort";

/** The name of the unit the report belongs to, which the printed report shows on every page. */
export const useOwnerName = (owner: IReportOwner, reads: PrintReadPort) =>
	useQuery({
		queryKey: ["reportPrintOwner", owner.level, owner.id],
		queryFn: async () => {
			const found = await reads.getUnit(owner.level, owner.id);
			// An owner deleted since the report was opened answers with no one, and its name would never arrive.
			if (found === null || found === undefined) {
				throw new Error(
					`The unit ${owner.id} on level ${owner.level} was not found`,
				);
			}
			return found.name;
		},
	});
