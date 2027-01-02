import type { Locator, Page } from "@playwright/test";
import { BlackoutPeriodDialog } from "./BlackoutPeriodDialog";
import { RecurringBlackoutRuleDialog } from "./RecurringBlackoutRuleDialog";

/** Settings > Organization > Calendar. */
export class CalendarPage {
	page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	async addBlackoutPeriod(): Promise<BlackoutPeriodDialog> {
		await this.page
			.getByRole("button", { name: "Add Blackout Period" })
			.click();

		return new BlackoutPeriodDialog(this.page);
	}

	get addBlackoutPeriodButton(): Locator {
		return this.page.getByRole("button", { name: "Add Blackout Period" });
	}

	get addRecurringRuleButton(): Locator {
		return this.page.getByRole("button", { name: "Add Recurring Rule" });
	}

	async addRecurringRule(): Promise<RecurringBlackoutRuleDialog> {
		await this.addRecurringRuleButton.click();

		return new RecurringBlackoutRuleDialog(this.page);
	}

	/** Deletes the blackout period or recurring rule whose row shows the description, answering the question. */
	async deleteEntry(description: string): Promise<void> {
		await this.page
			.getByTestId("blackout-settings-table")
			.getByRole("row")
			.filter({
				has: this.page.getByRole("cell", { name: description, exact: true }),
			})
			.locator('[data-testid^="delete-"]')
			.click();
		await this.page
			.getByRole("dialog")
			.getByRole("button", { name: "Delete", exact: true })
			.click();
	}

	get blackoutPeriodsSection(): Locator {
		return this.page.getByText(
			"Blackout Periods & Recurring RulesDefine global",
		);
	}
}
