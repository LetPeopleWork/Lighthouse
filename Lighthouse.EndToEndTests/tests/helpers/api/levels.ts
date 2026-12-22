import type { APIRequestContext } from "@playwright/test";

/**
 * Removes every level above the level right above the Teams, with its units. Clearing the configuration
 * leaves such a level behind, and every later picture would show it.
 */
export async function removeUpperLevelsAddedOnTop(
	api: APIRequestContext,
): Promise<void> {
	const levels: { level: number }[] = await (
		await api.get("/api/latest/levels")
	).json();
	const addedOnTop = levels
		.map((held) => held.level)
		.filter((level) => level > 2)
		.sort((first, second) => second - first);

	for (const level of addedOnTop) {
		const units: { id: number }[] = await (
			await api.get(`/api/latest/levels/${level}/units`)
		).json();
		for (const unit of units) {
			await api.delete(`/api/latest/levels/${level}/units/${unit.id}`);
		}
		await api.delete(`/api/latest/levels/${level}`);
	}
}
