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
	 * there is nothing to click; with several it asks. The next step loads data from a
	 * board, or, for a tracker with nothing to load, already configures the unit.
	 */
	async selectWorkTrackingSystem(
		workTrackingSystemName: string,
	): Promise<void> {
		const connectionButton = this.page.getByRole("button", {
			name: workTrackingSystemName,
		});
		const nextStep = this.page.getByText("Use a wizard to quickly load").or(
			this.page.getByRole("heading", {
				name: "Work Item Types",
				exact: true,
				level: 6,
			}),
		);

		await expect(connectionButton.or(nextStep).first()).toBeVisible();
		if (await connectionButton.isVisible()) {
			await connectionButton.click();
		}
	}

	/** Goes on to the step that lists the types, by choosing to configure manually when the connection offers a wizard, unless the connection already opened it. */
	async goToConfigureStep(): Promise<void> {
		const typesHeading = this.page.getByRole("heading", {
			name: "Work Item Types",
			exact: true,
			level: 6,
		});
		const configureManually = this.page.getByRole("button", {
			name: "Configure Manually",
		});
		if (await configureManually.isVisible()) {
			await configureManually.click();
		} else if (!(await typesHeading.isVisible())) {
			await this.goToNextStep();
		}
		await expect(typesHeading).toBeVisible();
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
