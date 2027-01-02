import type { ILevelDataFreshness } from "../../models/AppSettings/DataFreshness";
import type { IBlackoutPeriod } from "../../models/BlackoutPeriod";
import type { IOptionalFeature } from "../../models/OptionalFeatures/OptionalFeature";
import type { IRecurringBlackoutRule } from "../../models/RecurringBlackoutRule";
import type { ITerminology } from "../../models/Terminology";
import {
	type BlackoutPeriodEntry,
	createBlackoutPeriod,
	createRecurringBlackoutRule,
	deleteBlackoutPeriod,
	deleteRecurringBlackoutRule,
	type RecurringBlackoutRuleEntry,
	readBlackoutDays,
	readBlackoutPeriods,
	readRecurringBlackoutRules,
	updateBlackoutPeriod,
	updateRecurringBlackoutRule,
} from "./calendar/blackoutCalendarOperations";
import {
	readDataFreshness,
	setDataFreshness,
} from "./freshness/dataFreshnessOperations";
import { refreshEveryUnit } from "./refresh/refreshEveryUnitOperation";
import {
	readOptionalFeatures,
	setOptionalFeature,
} from "./switches/optionalFeatureOperations";
import {
	readTerminology,
	saveTerminology,
} from "./words/terminologyOperations";

export interface IOrganisationApi {
	getTerminology(): Promise<ITerminology[]>;
	saveTerminology(terms: readonly ITerminology[]): Promise<void>;
	getOptionalFeatures(): Promise<IOptionalFeature[]>;
	setOptionalFeature(key: string, enabled: boolean): Promise<void>;
	getDataFreshness(): Promise<ILevelDataFreshness[]>;
	setDataFreshness(freshness: ILevelDataFreshness): Promise<void>;
	refreshEveryUnit(): Promise<void>;
	getBlackoutPeriods(): Promise<IBlackoutPeriod[]>;
	/** The days from `from` to `to`, both included, that a period or a recurring rule marks. */
	getBlackoutDays(from: string, to: string): Promise<string[]>;
	createBlackoutPeriod(period: BlackoutPeriodEntry): Promise<void>;
	updateBlackoutPeriod(id: number, period: BlackoutPeriodEntry): Promise<void>;
	deleteBlackoutPeriod(id: number): Promise<void>;
	getRecurringBlackoutRules(): Promise<IRecurringBlackoutRule[]>;
	createRecurringBlackoutRule(rule: RecurringBlackoutRuleEntry): Promise<void>;
	updateRecurringBlackoutRule(
		id: number,
		rule: RecurringBlackoutRuleEntry,
	): Promise<void>;
	deleteRecurringBlackoutRule(id: number): Promise<void>;
}

export class OrganisationApi implements IOrganisationApi {
	getTerminology(): Promise<ITerminology[]> {
		return readTerminology();
	}

	saveTerminology(terms: readonly ITerminology[]): Promise<void> {
		return saveTerminology(terms);
	}

	getOptionalFeatures(): Promise<IOptionalFeature[]> {
		return readOptionalFeatures();
	}

	setOptionalFeature(key: string, enabled: boolean): Promise<void> {
		return setOptionalFeature(key, enabled);
	}

	getDataFreshness(): Promise<ILevelDataFreshness[]> {
		return readDataFreshness();
	}

	setDataFreshness(freshness: ILevelDataFreshness): Promise<void> {
		return setDataFreshness(freshness);
	}

	refreshEveryUnit(): Promise<void> {
		return refreshEveryUnit();
	}

	getBlackoutPeriods(): Promise<IBlackoutPeriod[]> {
		return readBlackoutPeriods();
	}

	getBlackoutDays(from: string, to: string): Promise<string[]> {
		return readBlackoutDays(from, to);
	}

	createBlackoutPeriod(period: BlackoutPeriodEntry): Promise<void> {
		return createBlackoutPeriod(period);
	}

	updateBlackoutPeriod(id: number, period: BlackoutPeriodEntry): Promise<void> {
		return updateBlackoutPeriod(id, period);
	}

	deleteBlackoutPeriod(id: number): Promise<void> {
		return deleteBlackoutPeriod(id);
	}

	getRecurringBlackoutRules(): Promise<IRecurringBlackoutRule[]> {
		return readRecurringBlackoutRules();
	}

	createRecurringBlackoutRule(rule: RecurringBlackoutRuleEntry): Promise<void> {
		return createRecurringBlackoutRule(rule);
	}

	updateRecurringBlackoutRule(
		id: number,
		rule: RecurringBlackoutRuleEntry,
	): Promise<void> {
		return updateRecurringBlackoutRule(id, rule);
	}

	deleteRecurringBlackoutRule(id: number): Promise<void> {
		return deleteRecurringBlackoutRule(id);
	}
}
