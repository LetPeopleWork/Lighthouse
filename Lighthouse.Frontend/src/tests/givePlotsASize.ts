import { onTestFinished, vi } from "vitest";

/** Gives the plots a size, which jsdom does not: without one a chart draws its lines and no point. */
export const givePlotsASize = () => {
	const computed = window.getComputedStyle.bind(window);
	const size = vi
		.spyOn(window, "getComputedStyle")
		.mockImplementation((element, pseudo) =>
			element.matches(".MuiChartsSurface-root")
				? ({
						width: "800px",
						height: "400px",
						getPropertyValue: () => "",
					} as unknown as CSSStyleDeclaration)
				: computed(element, pseudo),
		);
	onTestFinished(() => size.mockRestore());
};
