import { expect, type Locator, type Page } from "@playwright/test";
import { BaseSettingsPage } from "./BaseSettingsPage";

export abstract class BaseAddWizard<T> extends BaseSettingsPage<T> {
	abstract setName(name: string): Promise<void>;

	async goToNextStep(): Promise<void> {
		await this.nextButton.click();
	}

	async create<TNew>(createPageHandler: (page: Page) => TNew): Promise<TNew> {
		await this.createButton.click();
		return createPageHandler(this.page);
	}

	/**
	 * With a single connection the wizard picks it by itself and opens the next step, so
	 * there is nothing to click; with several it asks. Wait for whichever one shows.
	 */
	async selectWorkTrackingSystem(
		workTrackingSystemName: string,
	): Promise<void> {
		const connectionButton = this.page.getByRole("button", {
			name: workTrackingSystemName,
		});
		const nextStep = this.page.getByText("Use a wizard to quickly load");

		await expect(connectionButton.or(nextStep)).toBeVisible();
		if (await connectionButton.isVisible()) {
			await connectionButton.click();
		}
	}

	get nextButton(): Locator {
		return this.page.getByRole("button", { name: "Next" });
	}

	get createButton(): Locator {
		return this.page.getByRole("button", { name: "Create" });
	}

	get cancelButton(): Locator {
		return this.page.getByRole("button", { name: "Cancel" });
	}

	get backButton(): Locator {
		return this.page.getByRole("button", { name: "Back" });
	}
}
