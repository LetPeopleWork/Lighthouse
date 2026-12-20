import { createTheme, ThemeProvider } from "@mui/material";
import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { describe, expect, it } from "vitest";
import type { IEntityReference } from "../../../models/EntityReference";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { TerminologyOverride } from "../../../services/TerminologyContext";
import ActiveWorkIndicator from "./ActiveWorkIndicator";

const Atlas: IEntityReference = { id: 1, name: "Atlas" };
const Borealis: IEntityReference = { id: 2, name: "Borealis" };

/** A tenant whose items on this level are Epics and whose Teams are Squads, so a hardcoded word cannot pass. */
const EpicsAndSquads = {
	[TERMINOLOGY_KEYS.FEATURE]: "Epic",
	[TERMINOLOGY_KEYS.TEAMS]: "Squads",
};

const renderTheIndicatorFor = (
	teams: IEntityReference[],
	theme = createTheme(),
) =>
	render(
		<ThemeProvider theme={theme}>
			<MemoryRouter>
				<TerminologyOverride terms={EpicsAndSquads}>
					<ActiveWorkIndicator teams={teams} />
				</TerminologyOverride>
			</MemoryRouter>
		</ThemeProvider>,
	);

/** The colour a stylesheet colour resolves to in the browser, so a theme colour can be compared with a computed one. */
const asComputed = (colour: string) => {
	const probe = document.createElement("span");
	probe.style.color = colour;
	return probe.style.color;
};

const theTooltipOf = async (indicator: HTMLElement) => {
	await userEvent.hover(indicator);
	return screen.findByRole("tooltip");
};

describe("The Active Work cell of an item", () => {
	it("names the Teams at work as links, in the tenant's word for the item", async () => {
		renderTheIndicatorFor([Atlas, Borealis]);

		const tooltip = await theTooltipOf(
			screen.getByTestId("active-work-indicator"),
		);

		expect(
			tooltip,
			"An active item must name its Teams in today's sentence, with the level's own word for the item instead of 'feature'.",
		).toHaveTextContent(
			/^This Epic is actively being worked on by: Atlas, Borealis$/,
		);
		expect(
			screen.getByRole("link", { name: "Atlas" }),
			"Each Team named must lead to that Team's page.",
		).toHaveAttribute("href", "/levels/1/units/1");
		expect(screen.getByRole("link", { name: "Borealis" })).toHaveAttribute(
			"href",
			"/levels/1/units/2",
		);
	});

	it("shows the hourglass and says no Teams are at work, in the tenant's words, when none is", async () => {
		renderTheIndicatorFor([]);

		const tooltip = await theTooltipOf(screen.getByTestId("no-active-work"));

		expect(
			tooltip,
			"An idle item must say so with the tenant's plural for Teams and word for the item, not 'teams' and 'feature'.",
		).toHaveTextContent(/^No Squads are currently working on this Epic$/);
	});

	it.each(["light", "dark"] as const)(
		"shows the Team links in the tooltip's own text colour, underlined, in the %s theme",
		async (mode) => {
			const theme = createTheme({ palette: { mode } });
			renderTheIndicatorFor([Atlas], theme);

			const tooltip = await theTooltipOf(
				screen.getByTestId("active-work-indicator"),
			);
			const tooltipText = getComputedStyle(
				tooltip.querySelector<HTMLElement>(".MuiTooltip-tooltip") ?? tooltip,
			);
			const link = getComputedStyle(
				within(tooltip).getByRole("link", { name: "Atlas" }),
			);

			expect(
				{
					colour: link.color,
					keepsTheThemesLinkColour:
						link.color === asComputed(theme.palette.primary.main),
					underlined: link.textDecoration.includes("underline"),
				},
				`A Team link on the tooltip must take the tooltip's own text colour (${tooltipText.color}), not the theme's link colour (${theme.palette.primary.main}), and be underlined so it still reads as a link; in the ${mode} theme it shows ${link.color}.`,
			).toEqual({
				colour: tooltipText.color,
				keepsTheThemesLinkColour: false,
				underlined: true,
			});
		},
	);
});
