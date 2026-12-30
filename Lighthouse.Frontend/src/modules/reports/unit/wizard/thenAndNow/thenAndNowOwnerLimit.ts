import { format, subDays } from "date-fns";
import { parseLocalDate } from "../../../../../utils/date/localDate";
import type { IReportTemplates } from "../../../models/Report";
import type { OwnerLimitOf } from "../../../models/ReportsAcrossOwners";
import { LONG_DAY } from "../longDay";
import { ownerCannotHold } from "../reportWindowCheck";
import { lengthOf, type ThenAndNowDraft, thenEndOf } from "./thenAndNowDraft";

/**
 * What stops an owner from holding the window as configured so far, or null when it holds it. Only Then can
 * be too long: Now is as long as Then and ends today, so it starts no earlier than a Then that ends by today.
 */
export const limitOfFor =
	(draft: ThenAndNowDraft, templates: IReportTemplates): OwnerLimitOf =>
	(owner) => {
		const thenLength = lengthOf(draft.thenLength);
		const thenEndDay = thenEndOf(draft, templates);
		const thenEnd = parseLocalDate(thenEndDay);
		const keptSince =
			owner.earliestStart === null ? null : parseLocalDate(owner.earliestStart);
		if (thenLength === null || thenEnd === null || keptSince === null)
			return null;
		return ownerCannotHold(
			{ side: "then", end: thenEndDay, lengthDays: thenLength },
			templates,
			owner,
		)
			? {
					keptSince: format(keptSince, LONG_DAY),
					window: "Then",
					windowStarts: format(subDays(thenEnd, thenLength - 1), LONG_DAY),
				}
			: null;
	};
