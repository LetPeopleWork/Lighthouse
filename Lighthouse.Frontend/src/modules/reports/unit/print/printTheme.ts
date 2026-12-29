import type { Theme } from "@mui/material/styles";
import type {} from "@mui/x-charts/themeAugmentation";
import { lightTheme } from "../../../../utils/theme/appThemes";

/** The theme of paper: light, and every chart fully drawn at once, since a page is taken the moment it is ready. */
export const printTheme: Theme = {
	...lightTheme,
	components: {
		...lightTheme.components,
		MuiChartsDataProvider: { defaultProps: { skipAnimation: true } },
	},
};
