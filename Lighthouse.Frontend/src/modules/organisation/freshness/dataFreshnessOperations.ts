import { graphql } from "../../../generated";
import type { ILevelDataFreshness } from "../../../models/AppSettings/DataFreshness";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { failWhenRefused } from "../refusedChange";

const dataFreshnessQuery = graphql(`
	query DataFreshness {
		dataFreshness {
			level
			maxAgeMinutes
		}
	}
`);

const setDataFreshnessMutation = graphql(`
	mutation SetDataFreshness($level: Int!, $maxAgeMinutes: Int!) {
		setDataFreshness(level: $level, maxAgeMinutes: $maxAgeMinutes) {
			refusal {
				reason
				message
			}
		}
	}
`);

export const readDataFreshness = async (): Promise<ILevelDataFreshness[]> =>
	(await askGraphQl(dataFreshnessQuery, {})).dataFreshness.map(
		({ level, maxAgeMinutes }) => ({ levelId: level, maxAgeMinutes }),
	);

export const setDataFreshness = async ({
	levelId,
	maxAgeMinutes,
}: ILevelDataFreshness): Promise<void> => {
	const { setDataFreshness: answer } = await askGraphQl(
		setDataFreshnessMutation,
		{ level: levelId, maxAgeMinutes },
	);
	failWhenRefused(answer.refusal);
};
