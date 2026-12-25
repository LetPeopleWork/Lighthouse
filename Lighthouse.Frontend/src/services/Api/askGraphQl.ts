import { getBackendUrl } from "../../utils/backendUrl";
import { ApiError } from "./ApiError";
import { BaseApiService } from "./BaseApiService";

/** A GraphQL operation as text, with the types of its answer and its variables. */
export interface GraphQlOperation<TAnswer, TVariables> {
	toString(): string;
	/** Never set: it only carries the two types. */
	__apiType?: (variables: TVariables) => TAnswer;
}

interface GraphQlError {
	readonly message: string;
	readonly extensions?: { readonly code?: string };
}

interface GraphQlAnswer<TAnswer> {
	readonly data?: TAnswer | null;
	readonly errors?: readonly GraphQlError[];
}

/** GraphQL answers a refusal with status 200, so each reason gets the status the rest of the app knows it by. */
const STATUS_OF_REASON = new Map([
	["not-allowed", 403],
	["not-found", 404],
]);

/** Every question goes to one address, so the server's log tells them apart by this name. */
const nameOf = (query: string): string | undefined =>
	/^\s*(?:query|mutation)\s+(\w+)/.exec(query)?.[1];

const failureFrom = ({ message, extensions }: GraphQlError): ApiError => {
	const reason = extensions?.code;
	const status = reason && STATUS_OF_REASON.get(reason);
	return status
		? new ApiError(status, message, undefined, undefined, reason)
		: new ApiError("GRAPHQL_ERROR", message, reason);
};

class GraphQlService extends BaseApiService {
	ask<TAnswer, TVariables>(
		operation: GraphQlOperation<TAnswer, TVariables>,
		variables: TVariables,
	): Promise<TAnswer> {
		const query = operation.toString();
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<GraphQlAnswer<TAnswer>>(
				"/graphql",
				{ query, operationName: nameOf(query), variables },
				{ baseURL: getBackendUrl() },
			);
			const { data, errors } = response.data;
			if (errors?.length) throw failureFrom(errors[0]);
			if (!data) {
				throw new ApiError(
					"INVALID_RESPONSE",
					"Received an unexpected response from the server.",
				);
			}
			return data;
		});
	}
}

const graphQlService = new GraphQlService();

/** Asks the server one GraphQL question. Any error in the answer fails the question, as a refused REST request does. */
export const askGraphQl = <TAnswer, TVariables>(
	operation: GraphQlOperation<TAnswer, TVariables>,
	variables: TVariables,
): Promise<TAnswer> => graphQlService.ask(operation, variables);
