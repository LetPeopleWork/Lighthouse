import type { Locator, Page } from "@playwright/test";

/** Where a connection to a folder is entered: one of the allowed folders, and optionally a folder inside it. */
export class AllowedFolderFields {
	readonly page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	get allowedFolder(): Locator {
		return this.page.getByRole("combobox", { name: "Allowed folder" });
	}

	get folderInside(): Locator {
		return this.page.getByLabel("Folder inside it (optional)", { exact: true });
	}

	get manageLink(): Locator {
		return this.page.getByRole("link", { name: "Manage allowed folders" });
	}

	/** The sentence below the choice, such as that no folder is allowed yet. */
	get note(): Locator {
		return this.page
			.locator(".MuiFormControl-root")
			.filter({ has: this.allowedFolder })
			.locator(".MuiFormHelperText-root");
	}

	/** Turns in the choice while the allowed folders are on their way. */
	get spinner(): Locator {
		return this.page.getByRole("progressbar", {
			name: "Loading the allowed folders",
		});
	}

	get couldNotLoad(): Locator {
		return this.page.getByText("Could not load the allowed folders.");
	}

	get retryButton(): Locator {
		return this.page.getByRole("button", { name: "Retry", exact: true });
	}

	async offeredFolders(): Promise<string[]> {
		await this.allowedFolder.click();
		const folders = await this.page.getByRole("option").allInnerTexts();
		await this.page.keyboard.press("Escape");
		return folders;
	}

	async choose(allowedFolder: string): Promise<void> {
		await this.allowedFolder.click();
		await this.page
			.getByRole("option", { name: allowedFolder, exact: true })
			.click();
	}

	async enterFolderInside(path: string): Promise<void> {
		await this.folderInside.fill(path);
	}
}
