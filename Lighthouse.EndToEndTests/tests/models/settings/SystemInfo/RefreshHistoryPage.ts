import type { Locator, Page } from "@playwright/test";

/** System, Refresh History: figures and a chart of the last refreshes, for all units or for one. */
export class RefreshHistoryPage {
	readonly page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	get panel(): Locator {
		return this.page.getByTestId("refresh-history-panel");
	}

	/** Chooses whose refreshes are shown; it stands there once the history has been read. */
	get entityChoice(): Locator {
		return this.panel.getByRole("combobox");
	}

	/** Shows the refreshes of one unit. A unit above the lowest level is listed twice: its items, and its forecast. */
	async showUnit(name: string): Promise<void> {
		await this.entityChoice.click();
		await this.page
			.getByRole("option")
			.filter({ hasText: name })
			.filter({ hasNotText: "Forecast" })
			.first()
			.click();
		await this.figure("Total Runs").waitFor();
	}

	/** One figure below the chart, such as "Success Rate" or "Last Run", found by its caption. */
	figure(caption: string): Locator {
		return this.panel
			.locator("div")
			.filter({ has: this.page.getByText(caption, { exact: true }) })
			.last();
	}

	/** Names the cards the last full read had to leave out, with what is wrong with each. */
	get unreadableCards(): Locator {
		return this.panel.getByText(/^\d+ cards? could not be read: /);
	}
}
