import { Alert } from "@mui/material";
import type React from "react";

/** What an upper unit's page shows when the unit is gone, the reader may not see it, or the address names no upper level. */
const UpperUnitUnavailable: React.FC = () => (
	<Alert severity="info" sx={{ mb: 2 }} data-testid="portfolio-no-access-alert">
		This portfolio is unavailable or you no longer have access. Contact a System
		Admin if you need access restored.
	</Alert>
);

export default UpperUnitUnavailable;
