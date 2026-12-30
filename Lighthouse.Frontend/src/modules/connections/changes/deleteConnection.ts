import { graphql } from "../../../generated";
import { ApiError } from "../../../services/Api/ApiError";
import { askGraphQl } from "../../../services/Api/askGraphQl";

const deleteConnectionMutation = graphql(`
	mutation DeleteConnection($id: Int!) {
		deleteConnection(id: $id) {
			refusal {
				reason
				message
			}
		}
	}
`);

const CONFLICT = 409;

/** Fails with the server's sentence when the connection stays, so a refusal cannot be taken for a success. */
export const deleteConnection = async (id: number): Promise<void> => {
	const { refusal } = (await askGraphQl(deleteConnectionMutation, { id }))
		.deleteConnection;
	if (refusal !== null) {
		throw new ApiError(
			CONFLICT,
			refusal.message,
			undefined,
			undefined,
			refusal.reason,
		);
	}
};
