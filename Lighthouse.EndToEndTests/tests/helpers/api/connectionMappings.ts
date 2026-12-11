import type { APIRequestContext } from "@playwright/test";

async function readVersion(
	api: APIRequestContext,
	connectionId: number,
): Promise<string> {
	const response = await api.get(
		`/api/latest/connection-mappings/${connectionId}`,
	);
	return (await response.json()).version;
}

/** A level is named by its number: 1 for the Teams, 2 for the level above. */
export type LevelNumber = 1 | 2;

export async function addMappedType(
	api: APIRequestContext,
	connectionId: number,
	level: LevelNumber,
	type: string,
): Promise<void> {
	await api.post(
		`/api/latest/connection-mappings/${connectionId}/levels/${level}/types`,
		{ data: { type, version: await readVersion(api, connectionId) } },
	);
}

/** Removes a type that no unit reads, so no unit needs to be confirmed. */
export async function removeMappedType(
	api: APIRequestContext,
	connectionId: number,
	level: LevelNumber,
	type: string,
): Promise<void> {
	await api.post(
		`/api/latest/connection-mappings/${connectionId}/levels/${level}/removals`,
		{
			data: {
				type,
				version: await readVersion(api, connectionId),
				confirmedUnits: [],
			},
		},
	);
}
