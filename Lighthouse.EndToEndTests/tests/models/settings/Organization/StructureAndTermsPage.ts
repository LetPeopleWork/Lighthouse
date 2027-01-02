import { expect, type Locator, type Page } from "@playwright/test";

export interface LevelNames {
	unitSingular: string;
	unitPlural: string;
	itemSingular: string;
	itemPlural: string;
}

/** Settings > Organization > Structure & terms: the Levels box and the Terminology configuration. */
export class StructureAndTermsPage {
	page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	get terminologyConfiguration(): Locator {
		return this.page.getByText("Terminology ConfigurationUse");
	}

	/** Enters the organisation's own word for the term that is seeded as `seeded`, and saves all words. */
	async changeWord(seeded: string, word: string): Promise<void> {
		await this.page
			.getByRole("textbox", { name: seeded, exact: true })
			.fill(word);
		await this.saveWordsButton.click();
	}

	get saveWordsButton(): Locator {
		return this.page.getByRole("button", { name: "Save Configuration" });
	}

	/** Removes the top level, answering its question. */
	async removeTopLevel(): Promise<void> {
		await this.levelsTable.getByRole("button", { name: /^Remove/ }).click();
		await this.page
			.getByRole("dialog")
			.getByRole("button", { name: "Remove", exact: true })
			.click();
	}

	/** The Levels box, once the levels have been read. */
	get levelsBox(): Locator {
		return this.page
			.locator(".MuiCard-root")
			.filter({
				has: this.page.getByRole("heading", { name: "Levels", exact: true }),
			})
			.last();
	}

	get levelsTable(): Locator {
		return this.page.getByRole("table", { name: "Levels" });
	}

	async waitUntilLevelsAreShown(): Promise<void> {
		await expect(
			this.page.locator('[data-widget-status="ready"]').filter({
				has: this.levelsTable,
			}),
		).toBeVisible();
	}

	/** The unit words of the rows, from the top level down to the Teams. */
	async unitPluralsTopFirst(): Promise<string[]> {
		const cells = this.levelsTable.getByRole("row").locator("td:nth-child(2)");
		return (await cells.allTextContents()).map(
			(words) => words.split(" · ")[1] ?? words,
		);
	}

	/** Adds a level on top through the one button above the Levels table and its names dialog. */
	async addLevelOnTop(names: LevelNames): Promise<void> {
		await this.page
			.getByRole("button", { name: /^\+ Add a level above / })
			.click();
		const dialog = this.page.getByRole("dialog");
		await dialog
			.getByLabel("Name (singular)", { exact: true })
			.fill(names.unitSingular);
		await dialog
			.getByLabel("Name (plural)", { exact: true })
			.fill(names.unitPlural);
		await dialog.getByLabel("Item name (singular)").fill(names.itemSingular);
		await dialog.getByLabel("Item name (plural)").fill(names.itemPlural);
		await dialog.getByRole("button", { name: "Add", exact: true }).click();
		await expect(dialog).toBeHidden();
	}

	/** The button that opens the rename dialog of one level, named by its ordinal (1 is where the work is done). */
	editLevelButton(ordinal: number): Locator {
		return this.levelsTable
			.getByRole("row")
			.filter({
				has: this.page.getByRole("cell", { name: `${ordinal}`, exact: true }),
			})
			.getByRole("button", { name: "Edit" });
	}

	/** Opens the rename dialog of one level, named by its ordinal. */
	async openRenameLevel(ordinal: number): Promise<RenameLevelDialog> {
		await this.editLevelButton(ordinal).click();

		const dialog = new RenameLevelDialog(this.page, ordinal);
		await expect(dialog.dialog).toBeVisible();
		return dialog;
	}
}

export class RenameLevelDialog {
	constructor(
		private readonly page: Page,
		private readonly ordinal: number,
	) {}

	get dialog(): Locator {
		return this.page.getByRole("dialog", {
			name: `Rename level ${this.ordinal}`,
		});
	}

	async saveNames(names: LevelNames): Promise<void> {
		await this.dialog
			.getByLabel("Name (singular)", { exact: true })
			.fill(names.unitSingular);
		await this.dialog
			.getByLabel("Name (plural)", { exact: true })
			.fill(names.unitPlural);
		await this.dialog
			.getByLabel("Item name (singular)")
			.fill(names.itemSingular);
		await this.dialog.getByLabel("Item name (plural)").fill(names.itemPlural);
		await this.dialog
			.getByRole("button", { name: "Save", exact: true })
			.click();
	}

	async cancel(): Promise<void> {
		await this.dialog.getByRole("button", { name: "Cancel" }).click();
		await expect(this.dialog).toBeHidden();
	}
}
