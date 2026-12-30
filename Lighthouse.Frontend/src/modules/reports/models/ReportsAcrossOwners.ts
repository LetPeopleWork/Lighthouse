import type {
	IReportListItem,
	IReportTemplateMetric,
	NewReport,
	ReportMetricKey,
	ReportOwnerRole,
	ReportTemplateKey,
} from "./Report";

/** A report on the Reports page, which lists the reports of every unit on every level in one place. */
export interface IReportAcrossOwners extends IReportListItem {
	ownerName: string;
}

export interface IReportsAcrossOwners {
	reports: IReportAcrossOwners[];
}

/** An owner the caller is Admin of and so may create a report on; `earliestStart` is null when it keeps every finished item. */
export interface IReportCreationOwner {
	ownerLevel: number;
	ownerId: number;
	ownerName: string;
	earliestStart: string | null;
}

/** What can be created for several owners at once, answered by the server so the browser holds no copy of the rules. */
export interface IReportCreationOptions {
	today: string;
	minimumLengthDays: number;
	templates: {
		templateKey: ReportTemplateKey;
		metricKeysByRole: Record<ReportOwnerRole, ReportMetricKey[]>;
		metrics: IReportTemplateMetric[];
		/** The charts a unit of each level can have; missing for a type without charts. */
		chartsByRole?: Record<
			ReportOwnerRole,
			{ key: string; settings: string[]; columns?: string[] }[]
		>;
	}[];
	owners: IReportCreationOwner[];
}

/** The most owners one creation run takes, and the most reports one selection acts on; the server refuses more. */
export const MOST_PER_BULK_RUN = 50;

export type INewReportsForOwners = NewReport & {
	owners: { ownerLevel: number; ownerId: number }[];
};

export interface IReportCreationOutcome {
	ownerLevel: number;
	ownerId: number;
	ownerName?: string;
	status: "created" | "notCreated";
	reportId?: number;
	code?: string;
	earliestStart?: string | null;
}

export interface IReportRemovalOutcome {
	reportId: number;
	status: "removed" | "notRemoved";
	code?: string;
}

/** Why an owner cannot hold the window: when its kept history starts and which window would start before that, and when, both as shown. */
export interface OwnerLimit {
	keptSince: string;
	window: "Then" | "Now";
	windowStarts: string;
}

export type OwnerLimitOf = (owner: IReportCreationOwner) => OwnerLimit | null;
