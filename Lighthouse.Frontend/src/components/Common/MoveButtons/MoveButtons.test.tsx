import { fireEvent, render, screen } from "@testing-library/react";
import { useState } from "react";
import { describe, expect, it } from "vitest";
import MoveButtons from "./MoveButtons";

/** Three entries that trade places, each with its own pair of buttons. */
const AList = () => {
	const [entries, setEntries] = useState(["First", "Second", "Third"]);
	const swap = (from: number, to: number) =>
		setEntries((list) => {
			const next = [...list];
			[next[from], next[to]] = [list[to], list[from]];
			return next;
		});
	return (
		<ol>
			{entries.map((entry, position) => (
				<li key={entry}>
					<MoveButtons
						name={entry}
						position={position}
						canMoveUp={position > 0}
						canMoveDown={position < entries.length - 1}
						onMoveUp={() => swap(position, position - 1)}
						onMoveDown={() => swap(position, position + 1)}
					/>
				</li>
			))}
		</ol>
	);
};

const press = (label: string) => {
	const button = screen.getByRole("button", { name: label });
	button.focus();
	fireEvent.click(button);
};

describe("the move buttons of an ordered list", () => {
	it("takes no focus until an entry has moved", () => {
		render(<AList />);

		expect(document.body).toHaveFocus();
	});

	it.each([
		["Move First down", "Move First down"],
		["Move Third up", "Move Third up"],
		["Move Second down", "Move Second up"],
		["Move Second up", "Move Second down"],
	])("leaves the focus, after '%s', on '%s'", (pressed, focused) => {
		render(<AList />);

		press(pressed);

		expect(screen.getByRole("button", { name: focused })).toHaveFocus();
	});
});
