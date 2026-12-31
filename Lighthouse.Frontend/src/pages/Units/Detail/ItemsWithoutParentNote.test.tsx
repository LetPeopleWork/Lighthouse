import { fireEvent, render, screen } from "@testing-library/react";
import type { ComponentProps } from "react";
import { describe, expect, it, vi } from "vitest";
import ItemsWithoutParentNote from "./ItemsWithoutParentNote";

const renderTheNote = (
	props: Pick<ComponentProps<typeof ItemsWithoutParentNote>, "count" | "look">,
) => {
	const onRetry = vi.fn();
	const { container } = render(
		<ItemsWithoutParentNote
			words={{ item: "Change", items: "Changes", unit: "Program" }}
			onRetry={onRetry}
			{...props}
		/>,
	);
	return { container, onRetry };
};

describe("The note on an upper unit's page about items without a parent on the next level up", () => {
	it("says how many items have no parent, in the words of the unit's level", () => {
		renderTheNote({ count: 1, look: "ready" });

		expect(
			screen.getByText("1 Change has no parent on the next level up."),
		).toBeInTheDocument();
	});

	it("shows nothing while the list loads, even when a count from before is at hand, and never zero", () => {
		const { container } = renderTheNote({ count: 3, look: "loading" });

		expect(
			container,
			"While the list loads the note must show nothing: a count of 0, or one from before, would read as the answer.",
		).toBeEmptyDOMElement();
	});

	it("shows nothing for a unit that has no level above, which carries no count", () => {
		const { container } = renderTheNote({ count: undefined, look: "ready" });

		expect(container).toBeEmptyDOMElement();
	});

	it("shows one line with a Retry that loads the list again when it cannot be loaded", () => {
		const { container, onRetry } = renderTheNote({
			count: 2,
			look: "error",
		});

		expect(container).toHaveTextContent(
			/^The note about items without a parent could not be loaded\.Retry$/,
		);
		fireEvent.click(screen.getByRole("button", { name: /Retry/ }));
		expect(onRetry).toHaveBeenCalledTimes(1);
	});
});
