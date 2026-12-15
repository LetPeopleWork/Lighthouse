import { fireEvent, render, screen } from "@testing-library/react";
import type React from "react";
import { describe, expect, it, vi } from "vitest";

type HeldElsewhere = { referenceId: string; holderName: string | null };

type NoteProps = {
	words?: { items: string; unit: string };
	items: HeldElsewhere[] | undefined;
	look: "loading" | "ready" | "error";
	onRetry: () => void;
};

const SEEDED_WORDS = { items: "Features", unit: "Portfolio" };

// The note is looked up when a test runs, so a missing component fails that test with a reason instead of failing
// the whole file before any test has run.
const theNote = "./ItemsHeldElsewhereNote";

async function renderTheNote(props: NoteProps) {
	const module = (await import(/* @vite-ignore */ theNote).catch(
		() => ({}),
	)) as Record<string, unknown>;
	const Note = (module.default ?? module.ItemsHeldElsewhereNote) as
		| React.FC<NoteProps>
		| undefined;
	expect(
		Note,
		"ItemsHeldElsewhereNote exports no component: the upper unit's Features tab has nothing to say which items another unit holds.",
	).toBeDefined();
	return render(Note ? <Note words={SEEDED_WORDS} {...props} /> : <div />);
}

const threeHeldElsewhere: HeldElsewhere[] = [
	{ referenceId: "EP-12", holderName: "Payments" },
	{ referenceId: "EP-19", holderName: "Payments" },
	{ referenceId: "EP-40", holderName: null },
];

describe("The note on an upper unit's Features tab about items another unit holds", () => {
	it("says how many items belong to another unit and names each holder, or no holder the reader may not see", async () => {
		const { container } = await renderTheNote({
			items: threeHeldElsewhere,
			look: "ready",
			onRetry: vi.fn(),
		});

		const text = container.textContent ?? "";
		expect(text).toContain(
			"3 Features your query returns belong to another Portfolio.",
		);
		expect(text).toMatch(/EP-12, EP-19\s*->\s*Payments/);
		expect(text).toMatch(/EP-40\s*->\s*\(no access\)/);
	});

	it("says it in the words of the unit's own level, whichever level that is", async () => {
		await renderTheNote({
			words: { items: "Objectives", unit: "Program" },
			items: [{ referenceId: "OD-1", holderName: "Program Odyssey" }],
			look: "ready",
			onRetry: vi.fn(),
		});

		expect(
			screen.queryByText(
				/1 Objectives your query returns belong to another Program/,
			),
			"On a level of Programs holding Objectives the note must use those words, not the Feature and Portfolio terms.",
		).toBeInTheDocument();
	});

	it("shows nothing while the list is on its way, never a count of zero", async () => {
		const { container } = await renderTheNote({
			items: undefined,
			look: "loading",
			onRetry: vi.fn(),
		});

		expect(container.textContent).toBe("");
	});

	it("shows nothing when the unit's query returns no item another unit holds", async () => {
		const { container } = await renderTheNote({
			items: [],
			look: "ready",
			onRetry: vi.fn(),
		});

		expect(container.textContent).toBe("");
	});

	it("says in one line that the note could not be loaded, with a Retry that asks again", async () => {
		const onRetry = vi.fn();
		const { container } = await renderTheNote({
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
