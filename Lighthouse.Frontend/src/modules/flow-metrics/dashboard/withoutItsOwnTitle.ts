/**
 * Whoever draws a large chart outside the Metrics tab names it in every state, so the title the chart draws for the tab is taken
 * out. The title is found by its h6 look and not by its element, because MUI also draws smaller texts as h6 elements, such as the
 * name of a state in a tooltip.
 */
export const WITHOUT_ITS_OWN_TITLE = {
	height: "100%",
	"& .MuiTypography-h6:first-of-type": { display: "none" },
};
