import { Close } from "@mui/icons-material";
import {
	Chip,
	IconButton,
	InputAdornment,
	Stack,
	TextField,
} from "@mui/material";
import type React from "react";
import type { IForecastInputCandidates } from "../../../models/Forecasts/ForecastInputCandidates";

interface RemainingItemsInputProps {
	workItemsTerm: string;
	remainingItems: number | null;
	/** Shown while the number is zero, because nothing can be forecast from it. */
	zeroHint: string;
	candidates: IForecastInputCandidates | null;
	onRemainingItemsChange: (value: number | null) => void;
}

const numberIn = (text: string): number | null => {
	const typed = Number(text);
	return text === "" || Number.isNaN(typed) ? null : typed;
};

/** The number as somebody types it, or takes it from what is in progress or in the backlog. */
const RemainingItemsInput: React.FC<RemainingItemsInputProps> = ({
	workItemsTerm,
	remainingItems,
	zeroHint,
	candidates,
	onRemainingItemsChange,
}) => {
	const isZero = remainingItems === 0;

	return (
		<>
			<TextField
				label={`Number of ${workItemsTerm}`}
				type="number"
				fullWidth
				value={remainingItems ?? ""}
				onChange={(e) => onRemainingItemsChange(numberIn(e.target.value))}
				error={isZero}
				helperText={isZero ? zeroHint : undefined}
				slotProps={{
					input: {
						endAdornment: remainingItems !== null && (
							<InputAdornment position="end">
								<IconButton
									aria-label="Clear remaining items"
									onClick={() => onRemainingItemsChange(null)}
									edge="end"
									size="small"
								>
									<Close />
								</IconButton>
							</InputAdornment>
						),
					},
				}}
			/>
			{candidates && (
				<Stack
					direction="row"
					spacing={1}
					sx={{ mt: 1, flexWrap: "wrap", gap: 0.5 }}
				>
					<Chip
						label={`Currently in Progress: ${candidates.currentWipCount}`}
						size="small"
						onClick={() => onRemainingItemsChange(candidates.currentWipCount)}
						variant="outlined"
					/>
					<Chip
						label={`Backlog: ${candidates.backlogCount}`}
						size="small"
						onClick={() => onRemainingItemsChange(candidates.backlogCount)}
						variant="outlined"
					/>
				</Stack>
			)}
		</>
	);
};

export default RemainingItemsInput;
