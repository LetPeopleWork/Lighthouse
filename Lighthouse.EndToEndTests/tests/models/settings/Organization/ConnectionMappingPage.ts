import { expect, type Locator, type Page } from "@playwright/test";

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

	async waitUntilPreviewIsShown(): Promise<void> {
		await expect(this.dialog.getByText(/^Removed: /)).toBeVisible();
	}

	async cancel(): Promise<void> {
		await this.dialog.getByRole("button", { name: "Cancel" }).click();
		await expect(this.dialog).toBeHidden();
	}
}
