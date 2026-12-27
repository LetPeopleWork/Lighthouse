import type { EvaluatorCondition } from "./evaluateCondition";

/** The conditions of a stored forecast filter; none when nothing is stored or it cannot be read. */
export const parseForecastFilterConditions = (
	json: string | null | undefined,
): readonly EvaluatorCondition[] => {
	if (!json || json.trim() === "") {
		return [];
	}
	try {
		const parsed = JSON.parse(json) as {
			conditions?: EvaluatorCondition[];
		};
		return parsed.conditions ?? [];
	} catch {
		return [];
	}
};
