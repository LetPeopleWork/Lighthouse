import { Box, RadioGroup, Stack, Typography } from "@mui/material";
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
			<RadioGroup row aria-labelledby={labelId} sx={{ columnGap: 3 }}>
				{[...starts, { key: EMPTY, name: "Empty" }].map(({ key, name }) => (
					<Box
						component="label"
						key={key}
						sx={{ display: "flex", alignItems: "center", gap: 1 }}
					>
						<Box
							component="input"
							type="radio"
							name={labelId}
							checked={(chosen ?? EMPTY) === key}
							disabled={disabled}
							onChange={() => onChoose(key || null)}
							sx={(theme) => ({
								accentColor: theme.palette.primary.main,
								width: 18,
								height: 18,
								m: 0,
							})}
						/>
						{name}
					</Box>
				))}
			</RadioGroup>
		</Stack>
	);
};

export default StartFrom;
