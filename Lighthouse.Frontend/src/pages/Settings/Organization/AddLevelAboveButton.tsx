import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import type React from "react";
import { LicenseTooltip } from "../../../components/App/License/LicenseToolTip";
import type { ILevel } from "../../../models/Levels/Level";

/** The one way to add a level: above the top level, held back by the Premium tooltip once a third level would follow. */
const AddLevelAboveButton: React.FC<
	Readonly<{
		topLevel: ILevel;
		canAdd: boolean;
		onAdd: (topLevel: ILevel) => void;
	}>
> = ({ topLevel, canAdd, onAdd }) => (
	<Box sx={{ display: "flex", justifyContent: "flex-end", mb: 1 }}>
		<LicenseTooltip canUseFeature={canAdd} defaultTooltip="">
			<span>
				<Button
					size="small"
					sx={{ "&.Mui-disabled": { pointerEvents: "auto" } }}
					disabled={!canAdd}
					onClick={() => onAdd(topLevel)}
				>
					{`+ Add a level above ${topLevel.unitPlural}`}
				</Button>
			</span>
		</LicenseTooltip>
	</Box>
);

export default AddLevelAboveButton;
