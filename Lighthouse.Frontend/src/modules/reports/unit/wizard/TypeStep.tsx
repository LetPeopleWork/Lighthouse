import {
	Alert,
	Box,
	Button,
	CircularProgress,
	FormControlLabel,
	Radio,
	RadioGroup,
	Stack,
	Typography,
} from "@mui/material";
import type React from "react";
import type { WidgetStatus } from "../../../../pages/Common/MetricsView/widgetStatus";
import { FROZEN_NOTE } from "./frozenNote";
import { capSentenceFor } from "./reportRefusalCopy";
import { allTypes, type ReportTypeOfWizard, reportTypes } from "./reportTypes";

const TYPES_COULD_NOT_LOAD = "Report types couldn't be loaded.";

interface TypeStepProps {
	status: WidgetStatus;
	chosen: ReportTypeOfWizard;
	onRetry: () => void;
	onChoose?: (type: ReportTypeOfWizard) => void;
	/** The types to choose from, when not every type can be. */
	offered?: readonly ReportTypeOfWizard[];
	/** The types the unit already has its one free report of, as the server names them. */
	full?: readonly string[];
	/** What the organization calls the unit the report is for. */
	ownerTerm?: string;
	/** A report being edited keeps the Type it was created with. */
	frozen?: boolean;
}

const NONE_FULL: readonly string[] = [];

const TypeStep: React.FC<Readonly<TypeStepProps>> = ({
	status,
	chosen,
	onRetry,
	onChoose,
	offered = allTypes,
	full = NONE_FULL,
	ownerTerm = "",
	frozen = false,
}) => {
	if (status === "loading") {
		return (
			<Box sx={{ display: "flex", justifyContent: "center", py: 4 }}>
				<CircularProgress />
			</Box>
		);
	}

	if (status === "error") {
		return (
			<Alert
				severity="error"
				action={
					<Button color="inherit" size="small" onClick={onRetry}>
						Retry
					</Button>
				}
			>
				{TYPES_COULD_NOT_LOAD}
			</Alert>
		);
	}

	return (
		<Stack spacing={1}>
			<RadioGroup value={chosen} aria-label="Type" sx={{ gap: 1 }}>
				{offered.map((key) => (
					<FormControlLabel
						key={key}
						value={key}
						control={
							<Radio
								disabled={frozen || full.includes(key)}
								onChange={() => onChoose?.(key)}
							/>
						}
						label={
							<Box>
								<Typography variant="subtitle1">
									{reportTypes[key].title}
								</Typography>
								<Typography variant="body2" color="text.secondary">
									{reportTypes[key].purpose}
								</Typography>
								{full.includes(key) && (
									<Typography variant="body2" color="text.secondary">
										{capSentenceFor(ownerTerm, reportTypes[key].title)}
									</Typography>
								)}
							</Box>
						}
						sx={{
							border: 1,
							borderColor: key === chosen ? "primary.main" : "divider",
							borderRadius: 1,
							m: 0,
							p: 1,
						}}
					/>
				))}
			</RadioGroup>
			{frozen && (
				<Typography variant="body2" color="text.secondary">
					{`Type · ${FROZEN_NOTE}`}
				</Typography>
			)}
		</Stack>
	);
};

export default TypeStep;
