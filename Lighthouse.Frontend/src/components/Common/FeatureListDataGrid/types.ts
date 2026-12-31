import type { GridRowId, GridValidRowModel } from "@mui/x-data-grid";
import type { IEntityReference } from "../../../models/EntityReference";
import type { IFeature } from "../../../models/Feature";
import type {
	FeatureMoveGate,
	FeatureMoveTarget,
} from "../../../models/FeatureOrdering";
import type { FeatureWarningTerms } from "../../../utils/features/featureWarningSentences";
import type { DataGridColumn, DataGridExportTable } from "../DataGrid/types";

/**
 * Everything the row menu needs, resolved by the grid that owns the rows. The column factory stays
 * ignorant of policy, licence and RBAC — it renders a verdict, it does not reach one.
 */
export interface FeatureOrderingBinding {
	resolveGate: (feature: IFeature) => FeatureMoveGate;
	/** The rows either side of this one AS SHOWN — hidden and filtered rows are jumped over. */
	neighboursFor: (feature: IFeature) => {
		firstId?: number;
		previousId?: number;
		nextId?: number;
	};
	onMove: (featureId: number, target: FeatureMoveTarget) => Promise<void>;
}

/** One set of words for every row, or the words of each row where the rows sit on different levels. */
export type TermsOfRow<TTerms> = TTerms | ((feature: IFeature) => TTerms);

export interface FeatureListDataGridProps {
	features: IFeature[];
	columns: DataGridColumn<IFeature & GridValidRowModel>[];
	storageKey: string;
	hideCompletedStorageKey: string;
	loading?: boolean;
	/** The look the list is in, for a page object to wait on. Without it the grid says nothing about its look. */
	status?: "loading" | "ready" | "error";
	/** The plural the list names its items by in search and Hide Completed; without it the Features term is used. */
	itemsTerm?: string;
	/** The words the warnings and dependencies are written in; without them the organisation's terms are used. */
	warningTerms?: TermsOfRow<FeatureWarningTerms>;
	/** Said when there are no Features at all. Without it the grid keeps its own wording. */
	emptyStateMessage?: string;
	/** Said when Hide Completed hides every Feature; given how many are held. Without it the empty message is used. */
	allCompletedMessage?: (completedCount: number) => string;
	/** What the could-not-load look says; without it the shared wording is used. */
	failureMessage?: string;
	/** Offers Retry on the could-not-load look. */
	onRetry?: () => void;
	/** Only where the list is the whole instance: an instance-wide ordinal shown inside a narrower subset reads as that subset's own numbering. */
	showPosition?: boolean;
	/** Enable CSV export and clipboard copy on this grid (default: false) - Premium Feature */
	enableExport?: boolean;
	/** Custom filename for CSV export (without extension) */
	exportFileName?: string;
	/** The whole exported table, built by the caller. Given one, the toolbar exports it verbatim. */
	exportTable?: (orderedRowIds: GridRowId[]) => DataGridExportTable;
	/** Called after a move lands, so the surface can re-read the order it just changed. */
	onOrderChanged?: () => void | Promise<void>;
	getActiveWorkTeams?: (feature: IFeature) => IEntityReference[];
	/** Whether a Team the reader may not see is at work on the item; without it no item is active through such a Team. */
	isActiveThroughUnreadableTeams?: (feature: IFeature) => boolean;
}
