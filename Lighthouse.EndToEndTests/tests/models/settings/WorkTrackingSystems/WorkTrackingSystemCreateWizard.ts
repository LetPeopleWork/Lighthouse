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

	/** Adds a type to the named level of the "Item types per level" step, such as "Portfolio", when the board uses a type the proposal lacks. */
	async addItemTypeToLevel(levelName: string, type: string): Promise<void> {
		await this.page
			.getByRole("heading", { name: "Item types per level" })
			.waitFor();
		const levelRow = this.page
			.locator("div")
			.filter({
				has: this.page.getByText(`${levelName} level`, { exact: true }),
			})
			.filter({ has: this.page.getByRole("button", { name: "+ Add type" }) })
			.last();
		await levelRow.getByRole("button", { name: "+ Add type" }).click();
		const dialog = this.page.getByRole("dialog", {
			name: `Add a type to the ${levelName} level`,
		});
		await dialog.getByLabel("Type").fill(type);
		await dialog.getByRole("button", { name: "Add", exact: true }).click();
		await dialog.waitFor({ state: "hidden" });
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
