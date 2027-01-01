import type { Locator, Page } from "@playwright/test";
import { LighthousePage } from "../../app/LighthousePage";
import type { OverviewPage } from "../../overview/OverviewPage";
import { AllowedFolderFields } from "./AllowedFolderFields";

export class WorkTrackingSystemEditPage {
	page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	/** Shown in place of the other fields when the connection reads a folder. */
	get folderFields(): AllowedFolderFields {
		return new AllowedFolderFields(this.page);
	}

	async setConnectionName(name: string): Promise<void> {
		await this.page.getByLabel("Connection Name").fill(name);
	}

	async setWorkTrackingSystemOption(optionName: string, optionValue: string) {
		await this.page.getByLabel(optionName, { exact: true }).fill(optionValue);
	}

	async create(): Promise<OverviewPage> {
		await this.createButton.click();
		await this.page.waitForURL(
			(url) => url.pathname === "/settings/system/connections",
		);

		return new LighthousePage(this.page).goToOverview();
	}

	async scrollToTop(): Promise<void> {
		await this.page.keyboard.press("PageUp");
		await this.page.evaluate(() => {
			window.scrollTo({ top: 0, behavior: "auto" });
		});
	}

	get createButton(): Locator {
		return this.page.getByRole("button", { name: "Save" });
	}

	get reconnectBanner(): Locator {
		return this.page.getByText(
			"Reconnect required — the OAuth refresh token is no longer valid",
		);
	}

	get reconnectButton(): Locator {
		return this.page.getByRole("button", { name: "Reconnect", exact: true });
	}

	async clickReconnectAndWaitForPopup(): Promise<Page> {
		const popupPromise = this.page.context().waitForEvent("page");
		await this.reconnectButton.click();
		const popup = await popupPromise;
		await popup.waitForLoadState("domcontentloaded");
		return popup;
	}
}
