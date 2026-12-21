import type { Page } from "@playwright/test";
import { LighthousePage } from "../../app/LighthousePage";
import type { OverviewPage } from "../../overview/OverviewPage";

export class WorkTrackingSystemCreateWizard {
	page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	async selectWorkTrackingSystemType(type: string): Promise<void> {
		await this.page
			.getByRole("button", { name: `New ${type} Connection` })
			.click();
	}

	async setWorkTrackingSystemOption(optionName: string, optionValue: string) {
		await this.page.getByLabel(optionName, { exact: true }).fill(optionValue);
	}

	async setConnectionName(name: string): Promise<void> {
		await this.page.getByLabel("Connection Name").fill(name);
	}

	async goToNextStep(): Promise<void> {
		await this.page.getByRole("button", { name: "Next", exact: true }).click();
	}

	/** Keeps the types the step proposes for the tracker and moves on, once the levels are read. */
	async acceptTheProposedItemTypes(): Promise<void> {
		await this.page
			.getByRole("heading", { name: "Item types per level" })
			.waitFor();
		await this.goToNextStep();
	}

	async create(): Promise<OverviewPage> {
		await this.page
			.getByRole("button", { name: "Create", exact: true })
			.click();
		// The app leaves the wizard for System, Connections only once the connection is saved; moving on sooner cancels the save.
		await this.page.waitForURL(
			(url) => url.pathname === "/settings/system/connections",
		);
		return new LighthousePage(this.page).goToOverview();
	}

	async selectAuthenticationMethod(displayName: string): Promise<void> {
		await this.page
			.getByRole("combobox", { name: "Authentication Method" })
			.click();
		const listbox = this.page.getByRole("listbox");
		await listbox.getByRole("option", { name: displayName }).click();
	}
}
