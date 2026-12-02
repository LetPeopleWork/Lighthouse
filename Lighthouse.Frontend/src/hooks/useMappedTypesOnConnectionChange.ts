import { useCallback, useRef, useState } from "react";
import { keepMappedTypes } from "../components/Common/WorkItemTypes/mappedTypes";
import { fireAndForget } from "../utils/fireAndForget";

interface MappedTypesOnConnectionChangeOptions {
	/** The type names a connection maps to the unit's level. Without it a connection change leaves the ticks as they are. */
	mappedTypesOn?: (connectionId: number) => Promise<string[]>;
	/** The types ticked when the answer arrives, not when the connection changed. */
	tickedTypes: () => readonly string[];
	keepOnly: (kept: string[]) => void;
}

/**
 * When a person changes the connection, keeps only the ticked types the new connection maps to the unit's level.
 * The answer for a connection applies only while it is still the one chosen, so a late answer for an earlier
 * choice never changes the ticks; a failed read leaves them as they are and the types field says so.
 */
export function useMappedTypesOnConnectionChange({
	mappedTypesOn,
	tickedTypes,
	keepOnly,
}: MappedTypesOnConnectionChangeOptions) {
	const [droppedTypes, setDroppedTypes] = useState<string[]>([]);
	const [awaitingMapping, setAwaitingMapping] = useState(false);
	const chosenConnectionIdRef = useRef<number | null | undefined>(undefined);

	const keepTheMappedTypes = async (
		connectionId: number,
		levelTypesOn: (connectionId: number) => Promise<string[]>,
	) => {
		try {
			const levelTypes = await levelTypesOn(connectionId);
			if (chosenConnectionIdRef.current !== connectionId) return;
			const { kept, dropped } = keepMappedTypes(tickedTypes(), levelTypes);
			setDroppedTypes(dropped);
			keepOnly(kept);
			setAwaitingMapping(false);
		} catch (error) {
			console.error("Error reading the connection's mapping", error);
			if (chosenConnectionIdRef.current === connectionId) {
				setAwaitingMapping(false);
			}
		}
	};

	/** Follows a connection the form loaded with, which keeps every tick. */
	const followConnection = useCallback(
		(connectionId: number | null | undefined) => {
			chosenConnectionIdRef.current = connectionId;
		},
		[],
	);

	/** Returns whether it asked for the new connection's mapping. */
	const changeConnection = (
		connectionId: number | null | undefined,
		readsItemTypes: boolean,
	): boolean => {
		chosenConnectionIdRef.current = connectionId;
		setDroppedTypes([]);
		setAwaitingMapping(false);
		if (!mappedTypesOn || connectionId == null || !readsItemTypes) {
			return false;
		}
		setAwaitingMapping(true);
		fireAndForget(keepTheMappedTypes(connectionId, mappedTypesOn));
		return true;
	};

	return { droppedTypes, awaitingMapping, followConnection, changeConnection };
}
