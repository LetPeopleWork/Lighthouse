import {
	FormControlLabel,
	Stack,
	Switch,
	ToggleButton,
	ToggleButtonGroup,
	Typography,
} from "@mui/material";
import Grid from "@mui/material/Grid";
import type dayjs from "dayjs";
import type React from "react";
import { useState } from "react";
import ForecastInfoList from "../../../components/Common/Forecasts/ForecastInfoList";
import ForecastLikelihood from "../../../components/Common/Forecasts/ForecastLikelihood";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import type {
	IFeatureCandidate,
	IForecastInputCandidates,
} from "../../../models/Forecasts/ForecastInputCandidates";
import type { IForecast } from "../../../models/Forecasts/IForecast";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";
import type { ManualForecast } from "../ManualForecast";
import FeatureSelection from "./FeatureSelection";
import RemainingItemsInput from "./RemainingItemsInput";
import TargetDatePicker from "./TargetDatePicker";
import type { ManualForecastMode } from "./useManualForecast";
import { workLeftIn } from "./workLeftIn";

interface ManualForecasterProps {
	remainingItems: number | null;
	targetDate: dayjs.Dayjs | null;
	manualForecastResult: ManualForecast | null;
	forecastInputCandidates: IForecastInputCandidates | null;
	onRemainingItemsChange: (value: number | null) => void;
	onTargetDateChange: (date: dayjs.Dayjs | null) => void;
	mode?: ManualForecastMode;
	selectedFeatures?: IFeatureCandidate[];
	onModeChange?: (mode: ManualForecastMode) => void;
	onFeatureSelectionChange?: (features: IFeatureCandidate[]) => void;
	hasForecastFilter?: boolean;
	applyFilterOverride?: boolean;
	onApplyFilterOverrideChange?: (apply: boolean) => void;
}

const Percentiles: React.FC<{ title: string; forecasts: IForecast[] }> = ({
	title,
	forecasts,
}) =>
	forecasts.length > 0 && (
		<Grid container sx={{ mt: 2 }}>
			<Grid size={{ xs: 12 }}>
				<ForecastInfoList title={title} forecasts={forecasts} />
			</Grid>
		</Grid>
	);

const Likelihood: React.FC<{ forecast: ManualForecast }> = ({
	forecast: {
		whenForecasts,
		howManyForecasts,
		remainingItems,
		targetDate,
		likelihood,
		hasSufficientData,
	},
}) =>
	whenForecasts.length > 0 &&
	howManyForecasts.length > 0 &&
	targetDate && (
		<Grid size={{ xs: 12 }}>
			<ForecastLikelihood
				remainingItems={remainingItems ?? 0}
				targetDate={targetDate}
				likelihood={likelihood}
				hasSufficientData={hasSufficientData}
			/>
		</Grid>
	);

const ManualForecaster: React.FC<ManualForecasterProps> = ({
	remainingItems,
	targetDate,
	manualForecastResult,
	forecastInputCandidates,
	onRemainingItemsChange,
	onTargetDateChange,
	mode = "manual",
	selectedFeatures = [],
	onModeChange,
	onFeatureSelectionChange,
	hasForecastFilter = false,
	applyFilterOverride = true,
	onApplyFilterOverrideChange,
}) => {
	// Kept here because the search itself goes away while the reader types a number.
	const [featureSearchText, setFeatureSearchText] = useState("");
	const { getTerm } = useTerminology();
	const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);
	const throughputTerm = getTerm(TERMINOLOGY_KEYS.THROUGHPUT);
	const { licenseStatus } = useLicenseRestrictions();
	const isPremium = licenseStatus?.canUsePremiumFeatures ?? false;
	const zeroHint = `Forecasting requires at least 1 remaining ${workItemsTerm.toLowerCase()}.`;

	const changeMode = (newMode: ManualForecastMode | null) => {
		if (!newMode) return;
		if (newMode === "manual")
			onRemainingItemsChange(workLeftIn(selectedFeatures));
		onModeChange?.(newMode);
	};

	return (
		<Grid container spacing={3}>
			<Grid size={{ xs: 12 }}>
				<Stack
					direction="row"
					spacing={2}
					sx={{ alignItems: "center", flexWrap: "wrap" }}
				>
					<ToggleButtonGroup
						value={mode}
						exclusive
						onChange={(_, newMode) => changeMode(newMode)}
						aria-label="Forecast mode"
						size="small"
					>
						<ToggleButton value="manual" aria-label="Manual">
							Manual
						</ToggleButton>
						<ToggleButton value="features" aria-label="Features">
							Features
						</ToggleButton>
					</ToggleButtonGroup>
					{isPremium && hasForecastFilter && (
						<FormControlLabel
							control={
								<Switch
									checked={applyFilterOverride}
									onChange={(event) =>
										onApplyFilterOverrideChange?.(event.target.checked)
									}
								/>
							}
							label={`Use filtered ${throughputTerm}`}
						/>
					)}
				</Stack>
			</Grid>
			<Grid size={{ xs: 12, md: 6 }}>
				<Typography variant="subtitle2" gutterBottom>
					How many {workItemsTerm} need to be completed?
				</Typography>

				{mode === "manual" ? (
					<RemainingItemsInput
						workItemsTerm={workItemsTerm}
						remainingItems={remainingItems}
						zeroHint={zeroHint}
						candidates={forecastInputCandidates}
						onRemainingItemsChange={onRemainingItemsChange}
					/>
				) : (
					<FeatureSelection
						workItemsTerm={workItemsTerm}
						features={forecastInputCandidates?.features ?? []}
						selectedFeatures={selectedFeatures}
						zeroHint={zeroHint}
						searchText={featureSearchText}
						onSearchTextChange={setFeatureSearchText}
						onFeatureSelectionChange={onFeatureSelectionChange}
					/>
				)}

				{manualForecastResult && (
					<Percentiles
						title={`When will ${manualForecastResult.remainingItems} ${workItemsTerm} be done?`}
						forecasts={manualForecastResult.whenForecasts}
					/>
				)}
			</Grid>
			<Grid size={{ xs: 12, md: 6 }}>
				<Typography variant="subtitle2" gutterBottom>
					What is your target completion date?
				</Typography>
				<TargetDatePicker
					targetDate={targetDate}
					onTargetDateChange={onTargetDateChange}
				/>
				{manualForecastResult && (
					<Percentiles
						title={`How Many ${workItemsTerm} will you get done till ${manualForecastResult.targetDate?.toLocaleDateString()}?`}
						forecasts={manualForecastResult.howManyForecasts}
					/>
				)}
			</Grid>
			{manualForecastResult && <Likelihood forecast={manualForecastResult} />}
		</Grid>
	);
};

export default ManualForecaster;
