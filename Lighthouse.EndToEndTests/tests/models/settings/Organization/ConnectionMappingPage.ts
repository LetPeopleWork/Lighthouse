import { expect, type Locator, type Page } from "@playwright/test";
import { LighthousePage } from "../../app/LighthousePage";
import type { OverviewPage } from "../../overview/OverviewPage";

/** Settings > Organization > Connection mapping: a sub-tab per connection, each with chips per level. */
export class ConnectionMappingPage {
	readonly page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	get panel(): Locator {
		return this.page.getByTestId("connection-mapping-panel");
	}

	/** Opens the sub-tab of one connection and waits until its mapping has been read. */
	async openConnection(connectionName: string): Promise<void> {
		await this.panel
			.getByRole("tab", { name: connectionName, exact: true })
			.click();
		await expect(
			this.panel.getByRole("tab", { name: connectionName, exact: true }),
		).toHaveAttribute("aria-selected", "true");
		await expect(
			this.panel.getByRole("button", { name: "+ Add type" }).first(),
		).toBeVisible();
	}

	/** Adds a type to the level named by its unit word, e.g. "Program", and waits until its chip shows. */
	async addType(unitSingular: string, type: string): Promise<void> {
		await this.panel
			.getByText(`${unitSingular} level`, { exact: true })
			.locator("..")
			.getByRole("button", { name: "+ Add type" })
			.click();
		const dialog = this.page.getByRole("dialog", {
			name: `Add a type to the ${unitSingular} level`,
		});
		await dialog.getByLabel("Type").fill(type);
		await dialog.getByRole("button", { name: "Add", exact: true }).click();
		await expect(dialog).toBeHidden();
		await expect(this.typeChip(type)).toBeVisible();
	}

	/** The chip of one type on the level named by its unit word, e.g. "Team". */
	typeChip(type: string): Locator {
		return this.panel.locator(".MuiChip-root").filter({
			has: this.page.getByText(type, { exact: true }),
		});
	}

	async removeType(type: string): Promise<RemoveItemTypeDialog> {
		await this.typeChip(type).locator(".MuiChip-deleteIcon").click();

		const dialog = new RemoveItemTypeDialog(this.page);
		await expect(dialog.dialog).toBeVisible();
		await dialog.waitUntilReadersAreShown();
		return dialog;
	}

	/** The connection's Additional Fields, listed above its levels. */
	/** Opens the remove dialog of a type without waiting for the units it names. */
	async pressRemoveType(type: string): Promise<void> {
		await this.typeChip(type).locator(".MuiChip-deleteIcon").click();
	}

	get additionalFields(): Locator {
		return this.panel.getByRole("region", {
			name: "Additional fields (all levels)",
		});
	}

	/** Fills the dialog for a new Additional Field and presses Save. A connection in use asks about its units next. */
	async saveNewField(displayName: string, reference: string): Promise<void> {
		await this.additionalFields
			.getByRole("button", { name: "Add Field" })
			.click();
		const dialog = this.page.getByRole("dialog");
		await dialog.getByLabel("Display Name").fill(displayName);
		await dialog.getByLabel("Field Reference").fill(reference);
		await dialog.getByRole("button", { name: "Save", exact: true }).click();
	}

	/** The box of one level, named by its unit word: its types, its defaults and what it writes back. */
	levelBox(unitSingular: string): Locator {
		return (
			this.panel
				.locator(".MuiPaper-outlined")
				.filter({
					has: this.page.getByRole("heading", {
						name: `${unitSingular} level`,
						exact: true,
					}),
				})
				// The frame around all levels holds the heading as well; the level's own box comes after it.
				.last()
		);
	}

	/** The fields and each level's write-back are read on their own, after the mapping itself. */
	async waitUntilFieldsAndWriteBackAreShown(): Promise<void> {
		await expect(
			this.additionalFields.getByRole("button", { name: "Add Field" }),
		).toBeVisible();
		await expect(this.panel.getByRole("progressbar")).toHaveCount(0);
	}

	/** Adds one write-back under the level named by its unit word, and waits until the level lists it. */
	async addWriteBack(
		unitSingular: string,
		targetField: string,
		valueSource: string,
	): Promise<void> {
		const box = this.levelBox(unitSingular);
		await box.getByRole("button", { name: "Add write-back" }).click();
		const dialog = this.page.getByRole("dialog", { name: "Add write-back" });
		await dialog.getByRole("combobox", { name: "Target Field" }).click();
		await this.page
			.getByRole("option", { name: targetField, exact: true })
			.click();
		await dialog.getByRole("combobox", { name: "Sync Value" }).click();
		await this.page
			.getByRole("option", { name: valueSource, exact: true })
			.click();
		await dialog.getByRole("button", { name: "Save", exact: true }).click();
		await expect(dialog).toBeHidden();
		await expect(box.getByText(targetField, { exact: true })).toBeVisible();
	}

	/** The "Defaults" block under one level, named by its unit word, e.g. "Team". */
	levelDefaults(unitSingular: string): Locator {
		return this.panel.getByRole("region", {
			name: `${unitSingular} level defaults`,
		});
	}

	async setTheTeamsEstimationDefault(
		field: string,
		unit: string,
	): Promise<void> {
		const block = this.levelDefaults("Team");
		await block.getByRole("button", { name: "Edit Estimation" }).click();
		await block.getByRole("combobox", { name: "Estimation Field" }).click();
		await this.page.getByRole("option", { name: field, exact: true }).click();
		await block.getByRole("textbox", { name: "Estimation Unit" }).fill(unit);
	}

	async setThePortfoliosFeatureOwnerFieldDefault(field: string): Promise<void> {
		const block = this.levelDefaults("Portfolio");
		await block.getByRole("button", { name: "Edit Feature Owner" }).click();
		await block.getByRole("combobox", { name: "Feature Owner" }).click();
		await this.page.getByRole("option", { name: field, exact: true }).click();
	}

	/** Saves the level default being edited, answers the question with the button named by the answer, and returns to the overview. */
	async saveLevelDefaultAnswering(
		unitSingular: string,
		question: string,
		answer = "Save",
	): Promise<OverviewPage> {
		await this.levelDefaults(unitSingular)
			.getByRole("button", { name: "Save", exact: true })
			.click();
		const dialog = this.page.getByRole("dialog", { name: question });
		await dialog.getByRole("button", { name: answer, exact: true }).click();
		await dialog.waitFor({ state: "detached" });
		await expect(
			this.levelDefaults(unitSingular).getByRole("button", {
				name: "Save",
				exact: true,
			}),
		).toBeHidden();

		return new LighthousePage(this.page).goToOverview();
	}

	/** Presses Save of the one open editor in a level's defaults, without waiting for it to be taken. */
	async pressSaveDefault(unitSingular: string): Promise<void> {
		await this.levelDefaults(unitSingular)
			.getByRole("button", { name: "Save", exact: true })
			.click();
	}

	/** The question a Save of a level default asks before it is taken, such as "Change the Estimation default?". */
	get defaultQuestion(): Locator {
		return this.page.getByRole("dialog", { name: /default\?$/ });
	}

	async openCopyMappingFrom(): Promise<CopyMappingDialog> {
		await this.panel
			.getByRole("button", { name: "Copy mapping from…" })
			.click();

		const dialog = new CopyMappingDialog(this.page);
		await expect(dialog.dialog).toBeVisible();
		await dialog.waitUntilPreviewIsShown();
		return dialog;
	}
}

export class RemoveItemTypeDialog {
	constructor(private readonly page: Page) {}

	get dialog(): Locator {
		return this.page.getByRole("dialog", {
			name: /^Remove .* from the .* level\?$/,
		});
	}

	async waitUntilReadersAreShown(): Promise<void> {
		await expect(this.dialog.getByText(/stop reading it:/)).toBeVisible();
	}

	get retryButton(): Locator {
		return this.dialog.getByRole("button", { name: "Retry" });
	}

	get removeButton(): Locator {
		return this.dialog.getByRole("button", { name: "Remove", exact: true });
	}

	async cancel(): Promise<void> {
		await this.dialog.getByRole("button", { name: "Cancel" }).click();
		await expect(this.dialog).toBeHidden();
	}
}

export class CopyMappingDialog {
	constructor(private readonly page: Page) {}

	get dialog(): Locator {
		return this.page.getByRole("dialog", { name: /^Copy mapping to / });
	}

	/** The connections the dialog offers under From. */
	async offeredSources(): Promise<string[]> {
		await this.dialog.getByRole("combobox", { name: "From" }).click();
		const options = this.page.getByRole("option");
		await options.first().waitFor();
		const names = await options.allInnerTexts();
		await this.page.keyboard.press("Escape");
		await expect(options).toHaveCount(0);
		return names;
	}

	async chooseSource(name: string): Promise<void> {
		await this.dialog.getByRole("combobox", { name: "From" }).click();
		await this.page.getByRole("option", { name, exact: true }).click();
	}

	get copyButton(): Locator {
		return this.dialog.getByRole("button", { name: "Copy mapping" });
	}

	async waitUntilPreviewIsShown(): Promise<void> {
		await expect(this.dialog.getByText(/^Removed: /)).toBeVisible();
	}

	async cancel(): Promise<void> {
		await this.dialog.getByRole("button", { name: "Cancel" }).click();
		await expect(this.dialog).toBeHidden();
	}
}
