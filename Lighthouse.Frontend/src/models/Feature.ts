import { z } from "zod";
import {
	EntityReferenceSchema,
	type IEntityReference,
} from "./EntityReference";
import {
	FeatureDependencySchema,
	type IFeatureDependency,
} from "./FeatureDependency";
import { WhenForecastSchema } from "./Forecasts/forecastSchemas";
import { type IWhenForecast, WhenForecast } from "./Forecasts/WhenForecast";
import { TEAM_LEVEL } from "./Mapping/UnitLevel";
import { type IOutlookReason, OutlookReasonSchema } from "./OutlookReason";
import type { IWorkItem, StateCategory } from "./WorkItem";

/** A unit below an item that holds some of the item's directly-below children, and how far it is. */
export interface IUnitBelow {
	id: number;
	name: string;
	level: number;
	done: number;
	total: number;
}

/** One row of an item's Progress: the unit holding some of its work, and how much of it remains. */
export interface IProgressHolder {
	id: number;
	name: string;
	level: number;
	remainingWork: number;
	totalWork: number;
}

export const UnitBelowSchema = z.object({
	id: z.number(),
	name: z.string(),
	level: z.number(),
	done: z.number(),
	total: z.number(),
});

export interface IFeature extends IWorkItem {
	lastUpdated: Date;
	isUsingDefaultFeatureSize: boolean;
	hasNoChildWorkItemsYet?: boolean;
	size: number;
	owningTeam: string;
	remainingWork: { [key: number]: number };
	totalWork: { [key: number]: number };
	projects: IEntityReference[];
	// The id of the level that holds the item, the lowest one when several do; absent when no unit holds it.
	level?: number;
	forecasts: IWhenForecast[];
	// When work on this Feature begins, and where that answer came from. Optional for the same reason
	// every other additive field here is: a fixture built before it existed is still a fixture, and an
	// older instance must not crash a newer client.
	startForecast?: IFeatureStart;
	teamForecasts?: IFeatureTeamForecast[];
	// Non-empty means no forecast exists at all, and names the teams to chase.
	teamsWithoutForecast?: string[];
	// Every reason this item has no date, grouped by kind; empty when it has one.
	outlookReasons?: IOutlookReason[];
	// Done and total items one level below, from the backend.
	progressDone?: number;
	progressTotal?: number;
	// The readable units below that hold the items directly below an item above the Teams; absent means none.
	unitsBelow?: IUnitBelow[];
	// The place in the order across the whole instance, supplied by the backend and never counted here.
	position?: number;
	// The move verdict is the SERVER's, never re-derived here. `projects` has already had the Portfolios
	// the caller cannot read removed from it, and is empty for a Feature in no Portfolio at all, so a
	// client-side rule written over it would grant the move in both of those cases.
	canMove?: boolean;
	moveBlockReason?: string;
	blockingPortfolios?: IEntityReference[];
	// Which Features this one is waiting on, named on the row. The server has already left out any link
	// pointing at something it does not hold, so this is not every link drawn in the tracker. Optional
	// for the same reason the other additive fields are: a fixture built before it existed still is one.
	dependsOn?: IFeatureDependency[];

	getRemainingWorkForFeature(): number;
	getRemainingWorkForTeam(id: number): number;
	getTotalWorkForFeature(): number;
	getTotalWorkForTeam(id: number): number;
}

/**
 * Where a Feature's start date came from. Carried rather than worked out from what is missing: "no
 * percentiles because work has started" and "no percentiles because nothing can be forecast" are
 * opposite situations that look identical from the outside.
 */
export type StartDateSource = "Unknown" | "Forecast" | "Observed";

export interface IFeatureStart {
	source: StartDateSource;
	// Set only when the source is Observed. A date here is a fact, not a percentile.
	observedDate?: Date;
	// Filled only when the source is Forecast. Empty otherwise, deliberately.
	percentiles: IWhenForecast[];
}

// One contributing team's share of a Feature, at both ends. Carried by the model and read by nothing
// yet - the table shows one forecast at four percentiles and no expander; the timeline's sub-lanes are
// what these are for.
export interface IFeatureTeamForecast {
	teamId: number;
	startPercentiles: IWhenForecast[];
	completionPercentiles: IWhenForecast[];
}

const WorkByTeamSchema = z.record(z.string(), z.number());

export const FeatureStartSchema = z.object({
	// Every Feature in a response is parsed as one array, so a value this enum does not know would
	// throw for the whole array and blank all three Feature tables entirely - not just this column, and
	// not just the one row. A source we cannot read means we cannot say when the Feature starts, which
	// is what Unknown already means, so it falls back rather than taking the page down.
	source: z.enum(["Unknown", "Forecast", "Observed"]).catch("Unknown"),
	observedDate: z.coerce
		.date()
		.nullish()
		.transform((value) => value ?? undefined),
	percentiles: z.array(WhenForecastSchema).optional().default([]),
});

export const FeatureTeamForecastSchema = z.object({
	teamId: z.number(),
	startPercentiles: z.array(WhenForecastSchema).optional().default([]),
	completionPercentiles: z.array(WhenForecastSchema).optional().default([]),
});

export const FeatureSchema = z.object({
	name: z.string(),
	id: z.number(),
	referenceId: z.string(),
	state: z.string(),
	type: z.string(),
	stateCategory: z.enum(["Unknown", "ToDo", "Doing", "Done"]),
	lastUpdated: z.coerce.date(),
	startedDate: z.coerce.date().nullable(),
	closedDate: z.coerce.date().nullable(),
	startedDay: z.string().nullish(),
	closedDay: z.string().nullish(),
	currentStateEnteredDay: z.string().nullish(),
	currentStateEnteredAt: z.coerce.date().nullable().optional(),
	cycleTime: z.number(),
	workItemAge: z.number(),
	size: z.number(),
	owningTeam: z.string(),
	isUsingDefaultFeatureSize: z.boolean(),
	hasNoChildWorkItemsYet: z.boolean().optional().default(false),
	parentWorkItemReference: z.string(),
	isBlocked: z.boolean().optional().default(false),
	url: z.string().nullable().optional(),
	projects: z.array(EntityReferenceSchema).optional().default([]),
	level: z.number().nullish(),
	remainingWork: WorkByTeamSchema,
	totalWork: WorkByTeamSchema,
	forecasts: z.array(WhenForecastSchema),
	startForecast: FeatureStartSchema.optional(),
	teamForecasts: z.array(FeatureTeamForecastSchema).optional().default([]),
	teamsWithoutForecast: z.array(z.string()).optional().default([]),
	outlookReasons: z.array(OutlookReasonSchema).optional().default([]),
	progressDone: z.number().optional().default(0),
	progressTotal: z.number().optional().default(0),
	unitsBelow: z.array(UnitBelowSchema).optional().default([]),
	position: z.number().nullable().optional(),
	canMove: z.boolean().nullable().optional(),
	moveBlockReason: z.string().nullable().optional(),
	blockingPortfolios: z.array(EntityReferenceSchema).optional().default([]),
	dependsOn: z.array(FeatureDependencySchema).optional().default([]),
});

export type FeatureData = z.infer<typeof FeatureSchema>;

/**
 * How a percentile arrives from the backend and how it is held here. Written once because the two
 * forecast columns, the per-team breakdown and the aggregate all decode the same thing, and four
 * copies of one decision is four chances for them to stop agreeing.
 */
const asWhenForecasts = (
	percentiles: z.infer<typeof WhenForecastSchema>[],
): IWhenForecast[] =>
	percentiles.map((percentile) =>
		WhenForecast.new(
			percentile.probability,
			percentile.expectedDate,
			percentile,
		),
	);

/**
 * The units whose own share of this item Progress draws: the Teams that hold work in it, or, for an item
 * above the Teams, the units below that hold its directly-below items. A holder without work has no row.
 */
export const progressHoldersOf = (
	feature: IFeature,
	leafUnits: IEntityReference[],
): IProgressHolder[] => {
	const teams = leafUnits
		.filter((team) => feature.getTotalWorkForTeam(team.id) > 0)
		.map((team) => ({
			id: team.id,
			name: team.name,
			level: TEAM_LEVEL,
			remainingWork: feature.getRemainingWorkForTeam(team.id),
			totalWork: feature.getTotalWorkForTeam(team.id),
		}));
	const unitsBelow = (feature.unitsBelow ?? [])
		.filter((unit) => unit.total > 0)
		.map((unit) => ({
			id: unit.id,
			name: unit.name,
			level: unit.level,
			remainingWork: unit.total - unit.done,
			totalWork: unit.total,
		}));

	return [...teams, ...unitsBelow];
};

/** The whole item: the work of its Teams, or for an item above the Teams, the items directly below it. */
export const overallProgressOf = (
	feature: IFeature,
): { remainingWork: number; totalWork: number } => {
	if (Object.keys(feature.totalWork ?? {}).length > 0) {
		return {
			remainingWork: feature.getRemainingWorkForFeature(),
			totalWork: feature.getTotalWorkForFeature(),
		};
	}

	const total = feature.progressTotal ?? 0;
	return {
		remainingWork: total - (feature.progressDone ?? 0),
		totalWork: total,
	};
};

export class Feature implements IFeature {
	name!: string;
	id!: number;
	referenceId!: string;
	state!: string;
	type!: string;
	lastUpdated!: Date;
	isUsingDefaultFeatureSize!: boolean;
	hasNoChildWorkItemsYet?: boolean;
	parentWorkItemReference!: string;
	isBlocked!: boolean;

	projects: IEntityReference[] = [];
	level?: number;
	remainingWork: { [key: number]: number } = {};
	totalWork: { [key: number]: number } = {};
	forecasts: IWhenForecast[] = [];
	startForecast?: IFeatureStart;
	teamForecasts: IFeatureTeamForecast[] = [];
	teamsWithoutForecast: string[] = [];
	outlookReasons: IOutlookReason[] = [];
	progressDone = 0;
	progressTotal = 0;
	unitsBelow: IUnitBelow[] = [];
	position?: number;
	canMove?: boolean;
	moveBlockReason?: string;
	blockingPortfolios: IEntityReference[] = [];
	dependsOn: IFeatureDependency[] = [];

	owningTeam!: string;

	url = "";
	stateCategory: StateCategory = "Unknown";

	startedDate: Date = new Date();
	closedDate: Date = new Date();
	startedDay: string | null = null;
	closedDay: string | null = null;
	currentStateEnteredDay: string | null = null;
	currentStateEnteredAt: Date | null = null;

	cycleTime!: number;
	workItemAge!: number;
	size!: number;

	getRemainingWorkForTeam(id: number): number {
		return this.getWorkForTeam(id, this.remainingWork);
	}

	getTotalWorkForTeam(id: number): number {
		return this.getWorkForTeam(id, this.totalWork);
	}

	getCompletionPercentageForTeam(id: number): number {
		return Number.parseFloat(
			(
				(100 / this.getTotalWorkForTeam(id)) *
				this.getRemainingWorkForTeam(id)
			).toFixed(2),
		);
	}

	getRemainingWorkForFeature(): number {
		return this.getAllWork(this.remainingWork);
	}

	getTotalWorkForFeature(): number {
		return this.getAllWork(this.totalWork);
	}

	getCompletionPercentageForFeature(): number {
		return Number.parseFloat(
			(
				(100 / this.getTotalWorkForFeature()) *
				this.getRemainingWorkForFeature()
			).toFixed(2),
		);
	}

	getAllWork(work: { [key: number]: number }): number {
		if (!work) return 0;

		let totalWork = 0;
		const values = Object.values(work);

		for (const work of values) {
			totalWork += work;
		}

		return totalWork;
	}

	getWorkForTeam(id: number, work: { [key: number]: number }): number {
		if (!work) return 0;
		return work[id] ?? 0;
	}

	static fromParsed(data: FeatureData): Feature {
		const feature = new Feature();
		feature.name = data.name;
		feature.id = data.id;
		feature.referenceId = data.referenceId;
		feature.state = data.state;
		feature.type = data.type;
		feature.stateCategory = data.stateCategory;
		feature.lastUpdated = data.lastUpdated;
		// Backend StartedDate/ClosedDate are DateTime? — null for not-started/not-closed
		// items. IWorkItem types them as Date but consumers rely on the runtime null
		// (e.g. BaseMetricsView's `closedDate === null`), so preserve it rather than
		// coercing to epoch.
		feature.startedDate = data.startedDate as Date;
		feature.closedDate = data.closedDate as Date;
		feature.startedDay = data.startedDay ?? null;
		feature.closedDay = data.closedDay ?? null;
		feature.currentStateEnteredDay = data.currentStateEnteredDay ?? null;
		feature.currentStateEnteredAt = data.currentStateEnteredAt ?? null;
		feature.cycleTime = data.cycleTime;
		feature.workItemAge = data.workItemAge;
		feature.size = data.size;
		feature.owningTeam = data.owningTeam;
		feature.isUsingDefaultFeatureSize = data.isUsingDefaultFeatureSize;
		feature.hasNoChildWorkItemsYet = data.hasNoChildWorkItemsYet;
		feature.parentWorkItemReference = data.parentWorkItemReference;
		feature.isBlocked = data.isBlocked;
		feature.url = data.url ?? "";
		feature.projects = data.projects;
		feature.level = data.level ?? undefined;
		feature.remainingWork = data.remainingWork;
		feature.totalWork = data.totalWork;
		feature.forecasts = asWhenForecasts(data.forecasts);
		feature.startForecast = data.startForecast
			? {
					source: data.startForecast.source,
					observedDate: data.startForecast.observedDate,
					percentiles: asWhenForecasts(data.startForecast.percentiles),
				}
			: undefined;
		feature.teamForecasts = data.teamForecasts.map((forTeam) => ({
			teamId: forTeam.teamId,
			startPercentiles: asWhenForecasts(forTeam.startPercentiles),
			completionPercentiles: asWhenForecasts(forTeam.completionPercentiles),
		}));
		feature.teamsWithoutForecast = data.teamsWithoutForecast ?? [];
		feature.outlookReasons = data.outlookReasons;
		feature.progressDone = data.progressDone;
		feature.progressTotal = data.progressTotal;
		feature.unitsBelow = data.unitsBelow;
		feature.position = data.position ?? undefined;
		feature.canMove = data.canMove ?? undefined;
		feature.moveBlockReason = data.moveBlockReason ?? undefined;
		feature.blockingPortfolios = data.blockingPortfolios;
		feature.dependsOn = data.dependsOn;
		return feature;
	}
}
