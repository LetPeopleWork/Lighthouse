import { fireEvent, render, screen } from "@testing-library/react";
import type React from "react";
import { describe, expect, it, vi } from "vitest";

vi.mock("../../../services/TerminologyContext", async () => {
	const actual = await vi.importActual<
		typeof import("../../../services/TerminologyContext")
	>("../../../services/TerminologyContext");
	const tenantsWords: Record<string, string> = {
		feature: "Change",
		features: "Changes",
		portfolio: "Program",
		portfolios: "Programs",
	};
	return {
		...actual,
		useTerminology: () => ({
			getTerm: (key: string) => tenantsWords[key] ?? key,
		}),
	};
});

type NoteProps = {
	count: number | null | undefined;
	look: "loading" | "ready" | "error";
	onRetry: () => void;
};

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
	return render(Note ? <Note {...props} /> : <div />);
}

describe("The note on an upper unit's page about items without a parent on the next level up", () => {
	it("says how many items have no parent, in the tenant's words", async () => {
		await renderTheNote({ count: 3, look: "ready", onRetry: vi.fn() });

		expect(
			screen.queryByText(/3 Changes have no parent on the next level/),
			"The note must say that 3 Changes have no parent on the next level up, in the tenant's own word for the items.",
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
