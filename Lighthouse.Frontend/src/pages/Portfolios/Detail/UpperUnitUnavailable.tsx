import { Alert } from "@mui/material";
import type React from "react";

/**
 * What an upper unit's page shows when the unit is gone, the reader may not see it, or the address names no upper
 * level. Without a word for the unit it speaks of the page.
 */
const UpperUnitUnavailable: React.FC<{ readonly unitWord?: string }> = ({
	unitWord,
}) => (
	<Alert severity="info" sx={{ mb: 2 }} data-testid="portfolio-no-access-alert">
		This {unitWord ?? "page"} is unavailable or you no longer have access.
		Contact a System Admin if you need access restored.
	</Alert>
);

export default UpperUnitUnavailable;
