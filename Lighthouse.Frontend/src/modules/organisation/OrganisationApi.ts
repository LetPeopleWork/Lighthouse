import type { ILevelDataFreshness } from "../../models/AppSettings/DataFreshness";
import type { IOptionalFeature } from "../../models/OptionalFeatures/OptionalFeature";
import type { ITerminology } from "../../models/Terminology";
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
}
