import type { Locator, Page } from "@playwright/test";

export class CycleTimesEditor {
	constructor(public readonly page: Page) {}

	get section(): Locator {
		// The heading is the organisation's word alone, which other parts of the page show too.
		return this.page
			.locator(".MuiCard-root")
			.filter({
				has: this.page.getByRole("button", {
					name: "Add Cycle Time",
					exact: true,
				}),
			})
			.last();
	}

	definitionRow(name: string): Locator {
		return this.section.locator(".MuiCard-root", { hasText: name });
	}
}
