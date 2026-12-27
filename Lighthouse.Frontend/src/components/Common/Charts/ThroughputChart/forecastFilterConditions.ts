/** One condition of a forecast filter, as the server stores it. */
export type ForecastFilterCondition = {
	readonly fieldKey: string;
	readonly operator: string;
	readonly value: string;
};

/** The conditions of a stored forecast filter; none when nothing is stored or it cannot be read. */
export const parseForecastFilterConditions = (
	json: string | null | undefined,
): readonly ForecastFilterCondition[] => {
	if (!json || json.trim() === "") {
		return [];
	}
	try {
		const parsed = JSON.parse(json) as {
			conditions?: ForecastFilterCondition[];
		};
		return parsed.conditions ?? [];
	} catch {
		return [];
	}
};
