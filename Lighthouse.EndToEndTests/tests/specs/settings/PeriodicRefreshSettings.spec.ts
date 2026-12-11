import { expect, test } from "../../fixutres/LighthouseFixture";

test("Should keep a level's data freshness after leaving the field", async ({
	overviewPage,
}) => {
	const settingsPage = await overviewPage.lightHousePage.goToSettings();
	const refreshAndOrdering = await settingsPage.goToRefreshAndOrdering();

	const original = await refreshAndOrdering.getFreshnessMinutes(1);
	const changed = original === 137 ? 138 : 137;

	await refreshAndOrdering.setFreshnessMinutes(1, changed);

	try {
		const reloaded = await refreshAndOrdering.reload();
		expect(await reloaded.getFreshnessMinutes(1)).toBe(changed);
	} finally {
		await refreshAndOrdering.setFreshnessMinutes(1, original);
	}
});
