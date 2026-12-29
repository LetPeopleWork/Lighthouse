import CloseIcon from "@mui/icons-material/Close";
import { Box, IconButton, Typography } from "@mui/material";
import type React from "react";

interface SectionRowProps {
	name: string;
	disabled: boolean;
	onRemove: () => void;
	removeButtonRef: React.Ref<HTMLButtonElement>;
	/** What can be set inside the section, beside its name and below it on a narrow screen. Without it the name has the room. */
	children?: React.ReactNode;
	/** The buttons that move the section, before the one that removes it. */
	moveButtons: React.ReactNode;
}

/** One section of the report: what can be set inside it, its place, and taking it out. */
const SectionRow: React.FC<Readonly<SectionRowProps>> = ({
	name,
	disabled,
	onRemove,
	removeButtonRef,
	children,
	moveButtons,
}) => (
	<Box
		sx={{
			display: "grid",
			gridTemplateColumns: {
				xs: "1fr auto",
				sm: children ? "180px 1fr auto" : "1fr auto auto",
			},
			gridTemplateAreas: {
				xs: '"name buttons" "settings settings"',
				sm: '"name settings buttons"',
			},
			columnGap: 1,
			alignItems: "start",
			py: 0.5,
		}}
	>
		<Typography sx={{ gridArea: "name", overflowWrap: "anywhere", py: 1 }}>
			{name}
		</Typography>
		<Box sx={{ gridArea: "settings" }}>{children}</Box>
		<Box sx={{ gridArea: "buttons", display: "flex", pt: 0.5 }}>
			{moveButtons}
			<IconButton
				size="small"
				ref={removeButtonRef}
				aria-label={`Remove ${name}`}
				disabled={disabled}
				onClick={onRemove}
			>
				<CloseIcon fontSize="small" />
			</IconButton>
		</Box>
	</Box>
);

export default SectionRow;
