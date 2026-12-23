import type { Locator, Page } from "@playwright/test";
import { BaseAddWizard } from "../common/BaseAddWizard";

export class AddPortfolioWizard extends BaseAddWizard<AddPortfolioWizard> {
	constructor(readonly page: Page) {
		super(page, (page) => new AddPortfolioWizard(page));
	}

	/** Asked once the connections that can fill the unit's level have been read, when there are several. */
	get connectionQuestion(): Locator {
		return this.page.getByText(/^Select the connection to use for this /);
	}

	connectionChoice(connectionName: string): Locator {
		return this.page.getByRole("button", {
			name: connectionName,
			exact: true,
		});
	}

	setName(name: string): Promise<void> {
		return this.page
			.getByRole("textbox", { name: "Portfolio Name" })
			.fill(name);
	}

	/** Names a unit on any level; the field carries the word of its level, e.g. "Program Name". */
	setUnitName(name: string): Promise<void> {
		return this.page.getByRole("textbox", { name: / Name$/ }).fill(name);
	}
}
