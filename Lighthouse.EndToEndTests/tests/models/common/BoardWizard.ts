import type { Locator, Page } from "@playwright/test";
import { BaseWizard } from "./BaseWizard";

export class BoardWizard<T> extends BaseWizard<T> {
	constructor(
		page: Page,
		createPageHandler: (page: Page) => T,
		private readonly type: string,
	) {
		super(page, createPageHandler);
	}

	async selectByName(name: string): Promise<void> {
		await this.choice.click();
		await this.page.getByRole("option", { name }).click();
	}

	async offeredNames(): Promise<string[]> {
		await this.choice.click();
		const names = await this.page.getByRole("option").allInnerTexts();
		await this.page.keyboard.press("Escape");
		return names;
	}

	async confirm(): Promise<T> {
		await this.confirmButton.click();
		return this.createPageHandler(this.page);
	}

	get boardInformationPanel(): Locator {
		return this.page.getByText(
			new RegExp(`${this.type} Information(Query|${this.type})`),
		);
	}

	get dialog(): Locator {
		return this.page.getByRole("dialog", { name: `Select ${this.type}` });
	}

	get choice(): Locator {
		return this.page.getByRole("combobox", { name: this.type });
	}

	/** Turns while what can be picked is still on its way. */
	get spinner(): Locator {
		return this.dialog.getByRole("progressbar");
	}

	get retryButton(): Locator {
		return this.dialog.getByRole("button", { name: "Retry", exact: true });
	}

	get confirmButton(): Locator {
		return this.page.getByRole("button", { name: "Confirm" });
	}
}
