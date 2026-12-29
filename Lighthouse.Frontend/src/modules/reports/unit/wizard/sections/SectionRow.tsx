import { Box, Checkbox, FormControlLabel, FormHelperText } from "@mui/material";
import type React from "react";
import { useId } from "react";

interface SectionRowProps {
	name: string;
	ticked: boolean;
	/** Why the section cannot be ticked, for one that cannot; it can still be unticked. */
	notAddableBecause?: string;
	disabled: boolean;
	onTick: (ticked: boolean) => void;
	/** What can be set inside the section, beside its name and below it on a narrow screen. */
	children?: React.ReactNode;
	/** The buttons that move the section, at the right of its name's line. */
	moveButtons: React.ReactNode;
}

/** One section of the report: whether it is shown, and what can be set inside it. */
const SectionRow: React.FC<Readonly<SectionRowProps>> = ({
	name,
	ticked,
	notAddableBecause,
	disabled,
	onTick,
	children,
	moveButtons,
}) => {
	const whyId = useId();
	const isAddable = notAddableBecause === undefined;

	return (
		<Box
			sx={{
				display: "grid",
				gridTemplateColumns: { xs: "1fr auto", sm: "180px 1fr auto" },
				gridTemplateAreas: {
					xs: '"name buttons" "settings settings"',
					sm: '"name settings buttons"',
				},
				columnGap: 1,
				alignItems: "start",
				py: 0.5,
			}}
		>
			<Box sx={{ gridArea: "name", overflowWrap: "anywhere" }}>
				<FormControlLabel
					label={name}
					control={
						<Checkbox
							checked={ticked}
							disabled={disabled || !(isAddable || ticked)}
							onChange={(event) => onTick(event.target.checked)}
							slotProps={{
								input: { "aria-describedby": isAddable ? undefined : whyId },
							}}
						/>
					}
				/>
				{!isAddable && (
					<FormHelperText id={whyId} sx={{ mt: 0, ml: 4 }}>
						{notAddableBecause}
					</FormHelperText>
				)}
			</Box>
			<Box sx={{ gridArea: "settings", ml: { xs: 4, sm: 0 } }}>{children}</Box>
			<Box sx={{ gridArea: "buttons", display: "flex", pt: 0.5 }}>
				{moveButtons}
			</Box>
		</Box>
	);
};

export default SectionRow;
