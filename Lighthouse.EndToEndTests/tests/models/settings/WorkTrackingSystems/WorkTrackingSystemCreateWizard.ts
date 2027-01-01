import type { Locator, Page } from "@playwright/test";
import { LighthousePage } from "../../app/LighthousePage";
import type { OverviewPage } from "../../overview/OverviewPage";
import { AllowedFolderFields } from "./AllowedFolderFields";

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

	/** Shown in place of the other fields when the connection reads a folder. */
	get folderFields(): AllowedFolderFields {
		return new AllowedFolderFields(this.page);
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

	/** Stands on the first steps only; it cannot be pressed while something required is empty. */
	get nextButton(): Locator {
		return this.page.getByRole("button", { name: "Next", exact: true });
	}

	/** The Next button while the tracker is being asked whether the entered details work. */
	get validatingButton(): Locator {
		return this.page.getByRole("button", { name: "Validating..." });
	}

	get itemTypesHeading(): Locator {
		return this.page.getByRole("heading", { name: "Item types per level" });
	}

	get connectionNameField(): Locator {
		return this.page.getByLabel("Connection Name");
	}

	/** Presses Create and leaves what follows to the caller: a refused save keeps the wizard open. */
	async pressCreate(): Promise<void> {
		await this.page
			.getByRole("button", { name: "Create", exact: true })
			.click();
	}

	async create(): Promise<OverviewPage> {
		await this.pressCreate();
		// The app leaves the wizard for System, Connections only once the connection is saved; moving on sooner cancels the save.
		await this.page.waitForURL(
			(url) => url.pathname === "/settings/system/connections",
		);
		return new LighthousePage(this.page).goToOverview();
	}

	/** How to sign in. A card repository can be open to everyone, so its form calls this choice "Access". */
	get signInChoice(): Locator {
		return this.page.getByRole("combobox", {
			name: /^(Authentication Method|Access)$/,
		});
	}

	async offeredSignIns(): Promise<string[]> {
		await this.signInChoice.click();
		const names = await this.page.getByRole("option").allInnerTexts();
		await this.page.keyboard.press("Escape");
		return names;
	}

	async selectAuthenticationMethod(displayName: string): Promise<void> {
		await this.signInChoice.click();
		const listbox = this.page.getByRole("listbox");
		await listbox.getByRole("option", { name: displayName }).click();
	}

	/** The trackers the first step offers, once the server has named them. */
	async offeredTypes(): Promise<string[]> {
		const types = this.page.getByRole("button", {
			name: /^New .+ Connection$/,
		});
		await types.first().waitFor();
		return types.allInnerTexts();
	}
}
