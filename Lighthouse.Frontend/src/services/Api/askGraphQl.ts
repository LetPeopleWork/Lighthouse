/** A GraphQL operation as text, with the types of its answer and its variables. */
export interface GraphQlOperation<TAnswer, TVariables> {
	toString(): string;
	/** Never set: it only carries the two types. */
	__apiType?: (variables: TVariables) => TAnswer;
}

/** Placeholder: nothing is asked yet, so every question fails. */
export const askGraphQl = <TAnswer, TVariables>(
	_operation: GraphQlOperation<TAnswer, TVariables>,
	_variables: TVariables,
): Promise<TAnswer> =>
	Promise.reject(new Error("Lighthouse asks nothing over GraphQL yet."));
