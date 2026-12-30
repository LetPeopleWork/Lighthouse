import type React from "react";
import type { IReportOwner, IReportTemplates } from "../../../models/Report";
import type { ItemWordsOfUnit } from "../itemWordsOfUnit";

/** What the server offers for a report, and the words of the instance. */
export interface SectionsContext {
	templates: IReportTemplates;
	getTerm: (key: string) => string;
	/** What the unit's level calls its items; missing where the report is not for one unit. */
	itemWords?: ItemWordsOfUnit;
	/** The unit the report is for; missing where only completeness is asked. */
	unit?: IReportOwner;
	/** The name of a Cycle Time of the unit's own, or null when there is none by that number. */
	namedCycleTimeName?: (id: number) => string | null;
}

/** A section the type can put into a report. */
export interface OfferedSection {
	key: string;
	name: string;
	category?: string;
	/** Why the section cannot be added, for one that cannot. */
	notAddableBecause?: string;
}

/** A section of the report; the id tells two sections of one key apart. */
export interface SectionInReport {
	id: string;
	key: string;
	name: string;
	/** A title the user gave it, shown beside the name. */
	title?: string;
}

export interface SectionSettingsProps<TDraft> {
	sectionId: string;
	draft: TDraft;
	onChange: (draft: TDraft) => void;
	context: SectionsContext;
	disabled: boolean;
}

/** What a type of report says about its sections; the step that shows them knows no type. */
export interface ReportTypeSections<TDraft> {
	offered: (draft: TDraft, context: SectionsContext) => OfferedSection[];
	/** The sections the step lists, in the report's order. */
	inReport: (draft: TDraft, context: SectionsContext) => SectionInReport[];
	add: (draft: TDraft, context: SectionsContext, key: string) => TDraft;
	remove: (draft: TDraft, context: SectionsContext, id: string) => TDraft;
	move: (
		draft: TDraft,
		context: SectionsContext,
		id: string,
		direction: "up" | "down",
	) => TDraft;
	mayRepeat: boolean;
	nameOf: (draft: TDraft, context: SectionsContext) => string;
	withName: (draft: TDraft, name: string) => TDraft;
	/** Whether the report can be saved although the step lists none of its sections; missing for a type that always needs one. */
	mayListNone?: (draft: TDraft) => boolean;
	/** What the type asks beyond a name and one section. */
	isComplete?: (draft: TDraft, context: SectionsContext) => boolean;
	Settings?: React.FC<Readonly<SectionSettingsProps<TDraft>>>;
	/** Settings open under a section's row, one section at a time, instead of standing inside it. */
	settingsOpenUnderTheRow?: boolean;
	/** What the type has to ask about the unit before it can name its sections. */
	useUnitContext?: (unit: IReportOwner) => Partial<SectionsContext>;
}
