export type ForecastedUnit = {
	readonly level: number;
	readonly number: number;
};

/** A unit on a level without this forecast answers with nothing, and one that is gone is a failure of its own. */
export function answeredBy<T>(
	{ level, number }: ForecastedUnit,
	forecast: T | null | undefined,
): T {
	if (!forecast)
		throw new Error(
			`There is no forecast for unit ${number} on level ${level}.`,
		);
	return forecast;
}
