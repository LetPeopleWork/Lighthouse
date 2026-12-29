import { Checkbox, FormControlLabel } from "@mui/material";
import type React from "react";

const Ticked: React.FC<{
	readonly label: string;
	readonly checked: boolean;
	readonly disabled: boolean;
	readonly onChange: (checked: boolean) => void;
}> = ({ label, checked, disabled, onChange }) => (
	<FormControlLabel
		label={label}
		disabled={disabled}
		control={
			<Checkbox
				checked={checked}
				onChange={(event) => onChange(event.target.checked)}
			/>
		}
	/>
);

export default Ticked;
