import { graphql } from "../../../generated";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { failWhenRefused } from "../refusedChange";

const refreshEveryUnitMutation = graphql(`
	mutation RefreshEveryUnit {
		refreshEveryUnit {
			refusal {
				reason
				message
			}
		}
	}
`);

export const refreshEveryUnit = async (): Promise<void> => {
	const { refreshEveryUnit: answer } = await askGraphQl(
		refreshEveryUnitMutation,
		{},
	);
	failWhenRefused(answer.refusal);
};
