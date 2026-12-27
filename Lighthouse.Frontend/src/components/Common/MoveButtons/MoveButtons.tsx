import ArrowDownwardIcon from "@mui/icons-material/ArrowDownward";
import ArrowUpwardIcon from "@mui/icons-material/ArrowUpward";
import { IconButton } from "@mui/material";
import type React from "react";
import { useEffect, useRef } from "react";

interface MoveButtonsProps {
	/** What is moved, as both buttons name it. */
	name: string;
	/** Where it stands in its list, from 0. */
	position: number;
	canMoveUp: boolean;
	canMoveDown: boolean;
	onMoveUp: () => void;
	onMoveDown: () => void;
}

/** The up and down buttons of one entry in an ordered list; the keyboard stays with the entry it moved. */
const MoveButtons: React.FC<Readonly<MoveButtonsProps>> = ({
	name,
	position,
	canMoveUp,
	canMoveDown,
	onMoveUp,
	onMoveDown,
}) => {
	const upButton = useRef<HTMLButtonElement>(null);
	const downButton = useRef<HTMLButtonElement>(null);
	const positionBeforeTheMove = useRef<number | null>(null);

	const move = (onMove: () => void) => {
		positionBeforeTheMove.current = position;
		onMove();
	};

	// The browser drops focus when the pressed button turns disabled at the end of the list, or when its entry is
	// moved in the page. Focus goes back to that button, or to the other one once it can go no further.
	useEffect(() => {
		const before = positionBeforeTheMove.current;
		if (before === null || before === position) {
			return;
		}
		positionBeforeTheMove.current = null;
		const staysOnUp = position < before ? canMoveUp : !canMoveDown;
		(staysOnUp ? upButton : downButton).current?.focus();
	}, [position, canMoveUp, canMoveDown]);

	return (
		<>
			<IconButton
				size="small"
				ref={upButton}
				aria-label={`Move ${name} up`}
				disabled={!canMoveUp}
				onClick={() => move(onMoveUp)}
			>
				<ArrowUpwardIcon fontSize="small" />
			</IconButton>
			<IconButton
				size="small"
				ref={downButton}
				aria-label={`Move ${name} down`}
				disabled={!canMoveDown}
				onClick={() => move(onMoveDown)}
			>
				<ArrowDownwardIcon fontSize="small" />
			</IconButton>
		</>
	);
};

export default MoveButtons;
