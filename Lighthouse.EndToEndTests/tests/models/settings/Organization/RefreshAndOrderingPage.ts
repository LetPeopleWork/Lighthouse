import type { Locator, Page, Response } from "@playwright/test";

/** GraphQL answers a refused change with status 200, so the answer itself has to be read. */
const expectNoRefusal = async (
	response: Response,
	change: "setOptionalFeature" | "setDataFreshness",
): Promise<void> => {
	const body = await response.text();
	const answered = response.ok() ? JSON.parse(body).data?.[change] : undefined;
	if (answered?.refusal !== null) {
		throw new Error(`${change} answered ${response.status()}: ${body}`);
	}
};

/** The level numbers the Data Freshness rows are keyed by, whatever the configured words for them: 1 for the Teams, 2 for the level above. */
export type DataFreshnessLevel = 1 | 2;

/** Settings > Organization > Refresh & ordering. */
export class RefreshAndOrderingPage {
	page: Page;

	constructor(page: Page) {
		this.page = page;
	}

	async enableFeature(featureName: string): Promise<void> {
		const featureToggle = this.page
			.getByTestId(`${featureName}-toggle`)
			.getByRole("switch");

		if (await featureToggle.isChecked()) {
			return;
		}

		const switched = this.answerTo("SetOptionalFeature");

		await featureToggle.click();

		await expectNoRefusal(await switched, "setOptionalFeature");
	}

	/**
	 * Hands ordering ownership to this instance and waits for the switch to be taken, so a caller never
	 * navigates away on a stale "saved".
	 */
	async handOrderingOverToThisInstance(): Promise<void> {
		await this.enableFeature("FeatureOrdering");
	}

	private freshnessField(level: DataFreshnessLevel): Locator {
		return this.page
			.getByTestId(`data-freshness-${level}`)
			.getByRole("spinbutton");
	}

	async getFreshnessMinutes(level: DataFreshnessLevel): Promise<number> {
		return Number(await this.freshnessField(level).inputValue());
	}

	/** Fills the level's minutes and leaves the field, which is what saves it; waits for that save to land. */
	async setFreshnessMinutes(
		level: DataFreshnessLevel,
		minutes: number,
	): Promise<void> {
		const field = this.freshnessField(level);
		await field.fill(`${minutes}`);

		const saved = this.answerTo("SetDataFreshness");
		await field.blur();

		await expectNoRefusal(await saved, "setDataFreshness");
	}

	private answerTo(operationName: string): Promise<Response> {
		return this.page.waitForResponse(
			(response) =>
				response.url().includes("/api/graphql") &&
				response.request().postDataJSON()?.operationName === operationName,
		);
	}

	async reload(): Promise<RefreshAndOrderingPage> {
		await this.page.reload();
		return this;
	}

	get dataFreshnessSettings(): Locator {
		return this.page
			.locator(".MuiCard-root")
			.filter({ has: this.page.getByText("Data Freshness", { exact: true }) });
	}

	get behaviourSettings(): Locator {
		return this.page.getByText("Behaviour SettingsNameDescriptionEnabled", {
			exact: false,
		});
	}
}
