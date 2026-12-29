import { Close } from "@mui/icons-material";
import {
	Autocomplete,
	Chip,
	IconButton,
	Stack,
	TextField,
	Typography,
} from "@mui/material";
import type React from "react";
import type { IFeatureCandidate } from "../../../models/Forecasts/ForecastInputCandidates";
import { workLeftIn } from "./workLeftIn";

interface FeatureSelectionProps {
	workItemsTerm: string;
	features: IFeatureCandidate[];
	selectedFeatures: IFeatureCandidate[];
	/** Shown while the chosen ones have no work left, because nothing can be forecast from that. */
	zeroHint: string;
	searchText: string;
	onSearchTextChange: (text: string) => void;
	onFeatureSelectionChange?: (features: IFeatureCandidate[]) => void;
}

/** The number as the work left in the chosen Features together. */
const FeatureSelection: React.FC<FeatureSelectionProps> = ({
	workItemsTerm,
	features,
	selectedFeatures,
	zeroHint,
	searchText,
	onSearchTextChange,
	onFeatureSelectionChange,
}) => {
	const workLeft = workLeftIn(selectedFeatures);
	const notSelected = features.filter(
		({ id }) => !selectedFeatures.some((selected) => selected.id === id),
	);

	return (
		<>
			{features.length === 0 ? (
				<Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
					No features available
				</Typography>
			) : (
				<Autocomplete
					options={notSelected}
					getOptionLabel={(option) => option.name}
					value={null}
					inputValue={searchText}
					onInputChange={(_, newValue, reason) => {
						if (reason !== "reset") onSearchTextChange(newValue);
					}}
					onChange={(_, chosen) => {
						if (chosen) {
							onFeatureSelectionChange?.([...selectedFeatures, chosen]);
							onSearchTextChange("");
						}
					}}
					noOptionsText="No more features to add"
					disableCloseOnSelect={false}
					blurOnSelect={true}
					renderInput={(params) => (
						<TextField {...params} label="Add Feature" size="small" fullWidth />
					)}
				/>
			)}

			{selectedFeatures.length > 0 && (
				<Stack
					direction="row"
					spacing={1}
					sx={{ mt: 1, flexWrap: "wrap", gap: 0.5 }}
				>
					{selectedFeatures.map((feature) => (
						<Chip
							key={feature.id}
							label={feature.name}
							size="small"
							variant="filled"
							onDelete={() =>
								onFeatureSelectionChange?.(
									selectedFeatures.filter(({ id }) => id !== feature.id),
								)
							}
							deleteIcon={
								<IconButton aria-label={`Remove ${feature.name}`} size="small">
									<Close fontSize="small" />
								</IconButton>
							}
						/>
					))}
				</Stack>
			)}

			<Typography variant="body2" sx={{ mt: 1 }}>
				{workLeft} {workItemsTerm}
			</Typography>

			{workLeft === 0 && (
				<Typography variant="caption" color="error" sx={{ mt: 0.5 }}>
					{zeroHint}
				</Typography>
			)}
		</>
	);
};

export default FeatureSelection;
