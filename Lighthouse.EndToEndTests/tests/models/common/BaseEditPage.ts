import type { Locator } from "@playwright/test";
import { BaseSettingsPage } from "./BaseSettingsPage";

export abstract class BaseEditPage<T> extends BaseSettingsPage<T> {
	abstract save(): Promise<T>;

	async setName(newName: string): Promise<void> {
		await this.nameInput.fill(newName);
	}

	async getName(): Promise<string> {
		return (await this.nameInput.inputValue()) ?? "";
	}

	// Scoped to the General Configuration card: Premium pages also render the
	// cycle-time definitions editor, whose rows each carry a field labelled "Name".
	private get nameInput(): Locator {
		return this.page
			.locator(".MuiCard-root")
			.filter({
				has: this.page.getByRole("heading", { name: "General Configuration" }),
			})
			.getByLabel("Name", { exact: true });
	}

	/** The types section: the checkboxes of the types the connection maps onto this unit's level. */
	get workItemTypesSection(): Locator {
		return this.page
			.getByRole("heading", { name: "Work Item Types", exact: true, level: 6 })
			.locator('xpath=ancestor::div[contains(@class,"MuiCard-root")][1]');
	}

	async toggleAdvancedConfiguration(): Promise<void> {
		await this.page
			.getByRole("heading", { name: "Advanced Configuration" })
			.click();
	}

	async setEstimationField(estimationField: string): Promise<void> {
		await this.page.getByRole("heading", { name: "Estimation" }).click();

		await this.estimationFieldCombobox.click();
		await this.page.getByRole("option", { name: estimationField }).click();

		await this.page
			.getByRole("textbox", { name: "Estimation Unit" })
			.fill(estimationField);
	}

	get estimationFieldCombobox(): Locator {
		return this.page
			.locator("div")
			.filter({ hasText: /.*Estimation Field$/ })
			.getByRole("combobox");
	}

	get saveButton(): Locator {
		return this.page.getByRole("button", { name: "Save" });
	}
}
