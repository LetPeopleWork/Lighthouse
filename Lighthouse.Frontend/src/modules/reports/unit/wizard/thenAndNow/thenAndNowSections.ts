import type { ReportTypeSections } from "../sections/reportTypeSections";
import type { ThenAndNowDraft } from "./thenAndNowDraft";

export const thenAndNowSections: ReportTypeSections<ThenAndNowDraft> = {
	offered: () => [],
	inReport: () => [],
	add: (draft) => draft,
	remove: (draft) => draft,
	move: (draft) => draft,
	mayRepeat: false,
	nameOf: () => "",
	withName: (draft) => draft,
};
