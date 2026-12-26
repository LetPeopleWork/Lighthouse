import { Box, Checkbox, FormControlLabel, FormHelperText } from "@mui/material";
import type React from "react";
import { useId } from "react";

const NOT_CAPTURED = "Not captured for this report";

interface SectionRowProps {
	name: string;
	ticked: boolean;
	/** False for a metric the report being edited holds no values for, which can only be unticked. */
	captured: boolean;
	disabled: boolean;
	onTick: (ticked: boolean) => void;
	/** What can be set inside the section, beside its name and below it on a narrow screen. */
	children?: React.ReactNode;
}

/** One section of the report: whether it is shown, and what can be set inside it. */
const SectionRow: React.FC<Readonly<SectionRowProps>> = ({
	name,
	ticked,
	captured,
	disabled,
	onTick,
	children,
}) => {
	const whyId = useId();

	return (
		<Box
			sx={{
				display: "flex",
				flexDirection: { xs: "column", sm: "row" },
				columnGap: 2,
			}}
		>
			<Box sx={{ width: { sm: 200 }, flexShrink: 0 }}>
				<FormControlLabel
					label={name}
					control={
						<Checkbox
							checked={ticked}
							disabled={disabled || !(captured || ticked)}
							onChange={(event) => onTick(event.target.checked)}
							slotProps={{
								input: { "aria-describedby": captured ? undefined : whyId },
							}}
						/>
					}
				/>
				{!captured && (
					<FormHelperText id={whyId} sx={{ mt: 0, ml: 4 }}>
						{NOT_CAPTURED}
					</FormHelperText>
				)}
			</Box>
			<Box sx={{ ml: { xs: 4, sm: 0 } }}>{children}</Box>
		</Box>
	);
};

export default SectionRow;
