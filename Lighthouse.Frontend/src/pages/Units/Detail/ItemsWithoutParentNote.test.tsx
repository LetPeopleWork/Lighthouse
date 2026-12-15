import { fireEvent, render, screen } from "@testing-library/react";
import type React from "react";
import { describe, expect, it, vi } from "vitest";

type NoteProps = {
	words?: { items: string; unit: string };
	count: number | null | undefined;
	look: "loading" | "ready" | "error";
	onRetry: () => void;
};

const TENANTS_WORDS = { items: "Changes", unit: "Program" };

// The note is looked up when a test runs, so a missing component fails that test with a reason instead of failing
// the whole file before any test has run.
const theNote = "./ItemsWithoutParentNote";

async function renderTheNote(props: NoteProps) {
	const module = (await import(/* @vite-ignore */ theNote).catch(
		() => ({}),
	)) as Record<string, unknown>;
	const Note = (module.default ?? module.ItemsWithoutParentNote) as
		| React.FC<NoteProps>
		| undefined;
	expect(
		Note,
		"ItemsWithoutParentNote exports no component: an upper unit's page cannot say how many items have no parent.",
	).toBeDefined();
	return render(Note ? <Note words={TENANTS_WORDS} {...props} /> : <div />);
}

describe("The note on an upper unit's page about items without a parent on the next level up", () => {
	it("says how many items have no parent, in the tenant's words", async () => {
		await renderTheNote({ count: 3, look: "ready", onRetry: vi.fn() });

		expect(
			screen.queryByText(/3 Changes have no parent on the next level/),
			"The note must say that 3 Changes have no parent on the next level up, in the tenant's own word for the items.",
		).toBeInTheDocument();
	});

	it("says it in the words of the unit's own level, whichever level that is", async () => {
		await renderTheNote({
			words: { items: "Objectives", unit: "Strategy" },
			count: 2,
			look: "ready",
			onRetry: vi.fn(),
		});

		expect(
			screen.queryByText(/2 Objectives have no parent on the next level up/),
			"On a level whose items are Objectives the note must count Objectives, not the items of the level right above the Teams.",
		).toBeInTheDocument();
	});

	it("shows nothing while the list loads, even when a count from before is at hand, and never zero", async () => {
		const { container } = await renderTheNote({
			count: 3,
			look: "loading",
			onRetry: vi.fn(),
		});

		expect(
			container,
			"While the list loads the note must show nothing: a count of 0, or one from before, would read as the answer.",
		).toBeEmptyDOMElement();
	});

	it("shows nothing for a unit that has no level above, which carries no count", async () => {
		const { container } = await renderTheNote({
			count: undefined,
			look: "ready",
			onRetry: vi.fn(),
		});

		expect(container).toBeEmptyDOMElement();
	});

	it("shows one line with a Retry that loads the list again when it cannot be loaded", async () => {
		const onRetry = vi.fn();
		await renderTheNote({ count: undefined, look: "error", onRetry });

		const retry = screen.queryByRole("button", { name: /Retry/ });
		expect(
			retry,
			"When the list cannot be loaded the note must offer a Retry, not stay silent.",
		).toBeInTheDocument();
		if (retry) {
			fireEvent.click(retry);
		}
		expect(onRetry).toHaveBeenCalledTimes(1);
		expect(screen.queryByText(/have no parent/)).not.toBeInTheDocument();
	});
});
