import { fireEvent, render, screen } from "@testing-library/react";
import type { ComponentProps } from "react";
import { describe, expect, it, vi } from "vitest";
import type { IItemHeldElsewhere } from "../../../models/FeatureList";
import ItemsHeldElsewhereNote from "./ItemsHeldElsewhereNote";

type NoteProps = ComponentProps<typeof ItemsHeldElsewhereNote>;

const renderTheNote = (props: Omit<NoteProps, "words">) =>
	render(
		<ItemsHeldElsewhereNote
			words={{ item: "Objective", items: "Objectives", unit: "Program" }}
			{...props}
		/>,
	);

const threeHeldElsewhere: IItemHeldElsewhere[] = [
	{ referenceId: "EP-12", holderName: "Payments" },
	{ referenceId: "EP-19", holderName: "Payments" },
	{ referenceId: "EP-40", holderName: null },
];

describe("The note on an upper unit's Features tab about items another unit holds", () => {
	it("says how many items belong to another unit and names each holder, or no holder the reader may not see", () => {
		const { container } = renderTheNote({
			items: threeHeldElsewhere,
			look: "ready",
			onRetry: vi.fn(),
		});

		const text = container.textContent ?? "";
		expect(text).toContain(
			"3 Objectives your query returns belong to another Program.",
		);
		expect(text).toMatch(/EP-12, EP-19\s*->\s*Payments/);
		expect(text).toMatch(/EP-40\s*->\s*\(no access\)/);
	});

	it("shows nothing while the list is on its way, never a count of zero", () => {
		const { container } = renderTheNote({
			items: undefined,
			look: "loading",
			onRetry: vi.fn(),
		});

		expect(container.textContent).toBe("");
	});

	it("shows nothing when the unit's query returns no item another unit holds", () => {
		const { container } = renderTheNote({
			items: [],
			look: "ready",
			onRetry: vi.fn(),
		});

		expect(container.textContent).toBe("");
	});

	it("says in one line that the note could not be loaded, with a Retry that asks again", () => {
		const onRetry = vi.fn();
		const { container } = renderTheNote({
			items: undefined,
			look: "error",
			onRetry,
		});

		expect(container.textContent).not.toContain("belong to another");
		expect(container.textContent).toMatch(/could(n't| not) be loaded/i);
		fireEvent.click(screen.getByRole("button", { name: /retry/i }));
		expect(onRetry).toHaveBeenCalledTimes(1);
	});
});
