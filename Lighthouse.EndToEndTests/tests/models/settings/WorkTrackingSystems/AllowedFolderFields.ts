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
