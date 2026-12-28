import { useCallback, useState } from "react";

type ScopeChoice = {
	readonly definitionId: number;
	readonly question: string;
};

/**
 * The Cycle Time of the unit's own the reader narrowed a chart to, if any.
 *
 * It is chosen for one window only and is dropped once the window changes, so it is never
 * asked for the next window, and coming back to the old window does not bring it back.
 */
export function useScopeChoice(selectedQuestion: string): {
	readonly scopeDefinitionId: number | null;
	readonly chooseScope: (definitionId: number | null) => void;
} {
	const [scopeChoice, setScopeChoice] = useState<ScopeChoice | null>(null);
	if ((scopeChoice?.question ?? selectedQuestion) !== selectedQuestion) {
		setScopeChoice(null);
	}

	const chooseScope = useCallback(
		(definitionId: number | null) =>
			setScopeChoice(
				definitionId === null
					? null
					: { definitionId, question: selectedQuestion },
			),
		[selectedQuestion],
	);

	return {
		scopeDefinitionId:
			scopeChoice?.question === selectedQuestion
				? scopeChoice.definitionId
				: null,
		chooseScope,
	};
}
