import { graphql } from "../../../generated";
import type { ITerminology } from "../../../models/Terminology";
import { ApiError } from "../../../services/Api/ApiError";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { failWhenRefused } from "../refusedChange";

const terminologyQuery = graphql(`
	query Terminology {
		terminology {
			key
			value
			defaultValue
			description
			namesALevel
		}
	}
`);

const saveTerminologyMutation = graphql(`
	mutation SaveTerminology($terms: [TermInput!]!) {
		saveTerminology(terms: $terms) {
			refusal {
				reason
				message
			}
		}
	}
`);

export const readTerminology = async (): Promise<ITerminology[]> => {
	const { terminology } = await askGraphQl(terminologyQuery, {});
	if (!Array.isArray(terminology)) {
		throw new ApiError(
			"INVALID_RESPONSE",
			"Received an unexpected response from the server.",
		);
	}
	return [...terminology];
};

export const saveTerminology = async (
	terms: readonly ITerminology[],
): Promise<void> => {
	const { saveTerminology: answer } = await askGraphQl(
		saveTerminologyMutation,
		{ terms: terms.map(({ key, value }) => ({ key, value })) },
	);
	failWhenRefused(answer.refusal);
};
