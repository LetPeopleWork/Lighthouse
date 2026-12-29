import {
	Box,
	FormHelperText,
	Stack,
	TextField,
	Typography,
} from "@mui/material";
import type React from "react";
import { useId } from "react";
import type { ReportTypeStepProps } from "../reportTypeStepProps";
import { daysBackOf, WRONG_DAYS_BACK } from "./daysBack";
import type { MetricsReportDraft } from "./metricsReportDraft";

/** What the report starts from: how many days back it reaches, always up to today. */
const StartStep: React.FC<
	Readonly<ReportTypeStepProps<MetricsReportDraft>>
> = ({ draft, onChange, disabled }) => {
	const refusalId = useId();
	const isRefused = daysBackOf(draft.daysBack) === null;

	return (
		<Stack spacing={1}>
			<Box
				sx={{
					display: "flex",
					flexWrap: "wrap",
					alignItems: "center",
					gap: 1,
				}}
			>
				<Typography sx={{ mr: 1 }}>Time range</Typography>
				<TextField
					type="number"
					size="small"
					value={draft.daysBack}
					disabled={disabled}
					error={isRefused}
					onChange={(event) =>
						onChange({ ...draft, daysBack: event.target.value })
					}
					slotProps={{
						htmlInput: {
							"aria-label": "Time range in days back",
							"aria-describedby": isRefused ? refusalId : undefined,
							min: 1,
						},
					}}
					sx={{ width: 100 }}
				/>
				<Typography>days back, ending today</Typography>
			</Box>
			{isRefused && (
				<FormHelperText id={refusalId} error role="alert">
					{WRONG_DAYS_BACK}
				</FormHelperText>
			)}
		</Stack>
	);
};

export default StartStep;
