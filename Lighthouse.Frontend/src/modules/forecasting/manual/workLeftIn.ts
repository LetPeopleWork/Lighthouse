import type { IFeatureCandidate } from "../../../models/Forecasts/ForecastInputCandidates";

export const workLeftIn = (features: readonly IFeatureCandidate[]): number =>
	features.reduce((sum, { remainingWork }) => sum + remainingWork, 0);
