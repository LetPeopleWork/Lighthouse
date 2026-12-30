import {
	FormControlLabel,
	Radio,
	RadioGroup,
	Stack,
	Typography,
} from "@mui/material";
import type React from "react";
import { useId } from "react";

const EMPTY = "";

interface StartFromProps {
	readonly starts: readonly { readonly key: string; readonly name: string }[];
	/** Null while the report starts empty. */
	readonly chosen: string | null;
	readonly onChoose: (key: string | null) => void;
	readonly disabled: boolean;
}

/** The ready-made drafts a type hands in, and starting empty; nothing for a type that hands in none. */
const StartFrom: React.FC<StartFromProps> = ({
	starts,
	chosen,
	onChoose,
	disabled,
}) => {
	const labelId = useId();
	if (starts.length === 0) return null;

	return (
		<Stack direction="row" spacing={2} sx={{ alignItems: "center", mb: 2 }}>
			<Typography id={labelId}>Start from</Typography>
			<RadioGroup
				row
				aria-labelledby={labelId}
				value={chosen ?? EMPTY}
				onChange={(event) => onChoose(event.target.value || null)}
			>
				{[...starts, { key: EMPTY, name: "Empty" }].map(({ key, name }) => (
					<FormControlLabel
						key={key}
						value={key}
						label={name}
						control={<Radio />}
						disabled={disabled}
					/>
				))}
			</RadioGroup>
		</Stack>
	);
};

export default StartFrom;
