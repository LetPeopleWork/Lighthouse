import { fireEvent, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type {
	IUnitKey,
	IUnitReading,
} from "../../../models/Mapping/ConnectionMapping";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockConnectionMappingApi,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import RemoveItemTypeDialog from "./RemoveItemTypeDialog";

const COULD_NOT_SAVE = "Could not save. Try again.";

const squadA: IUnitReading = { level: 1, id: 11, name: "Squad A" };
const squadB: IUnitReading = { level: 1, id: 12, name: "Squad B" };

const openTheDialog = (
	getReaders: () => Promise<IUnitReading[]>,
	onRemove: (confirmedUnits: IUnitKey[]) => Promise<void>,
) => {
	const connectionMappingApi = {
		...createMockConnectionMappingApi(),
		getReaders: vi.fn(getReaders),
	};
	const onClose = vi.fn();
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({ connectionMappingApi })}
		>
			<RemoveItemTypeDialog
				connectionId={4}
				level={1}
				type="Spike"
				unitSingular="Squad"
				unitPlural="Squads"
				onRemove={onRemove}
				onClose={onClose}
			/>
		</ApiServiceContext.Provider>,
	);
	return { onClose, getReaders: connectionMappingApi.getReaders };
};

const theRemoveButton = () => screen.getByRole("button", { name: "Remove" });

describe("RemoveItemTypeDialog", () => {
	it("shows a spinner and holds Remove while it reads who reads the type", async () => {
		const { getReaders } = openTheDialog(
			() => new Promise<IUnitReading[]>(() => {}),
			vi.fn(),
		);

		expect(
			screen.getByRole("heading", {
				name: "Remove Spike from the Squad level?",
			}),
		).toBeInTheDocument();
		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(theRemoveButton()).toBeDisabled();
		expect(
			screen.getByText(
				"To move it to another level, Squads must tick it again there.",
			),
		).toBeInTheDocument();
		await waitFor(() => expect(getReaders).toHaveBeenCalledWith(4, 1, "Spike"));
	});

	it("says no unit reads the type, and removes it for none", async () => {
		const onRemove = vi.fn().mockResolvedValue(undefined);
		const { onClose } = openTheDialog(() => Promise.resolve([]), onRemove);

		expect(await screen.findByText("No Squads read it.")).toBeInTheDocument();
		expect(screen.queryByRole("progressbar")).not.toBeInTheDocument();
		fireEvent.click(theRemoveButton());

		await waitFor(() => expect(onClose).toHaveBeenCalledTimes(1));
		expect(onRemove).toHaveBeenCalledWith([]);
	});

	it("names the units that stop reading it and removes it for exactly those, holding Remove meanwhile", async () => {
		let finishTheRemoval = () => {};
		const onRemove = vi.fn(
			() =>
				new Promise<void>((resolve) => {
					finishTheRemoval = resolve;
				}),
		);
		const { onClose } = openTheDialog(
			() => Promise.resolve([squadA, squadB]),
			onRemove,
		);

		expect(
			await screen.findByText("These Squads stop reading it:"),
		).toBeInTheDocument();
		expect(screen.getByText("Squad A")).toBeInTheDocument();
		expect(screen.getByText("Squad B")).toBeInTheDocument();
		expect(theRemoveButton()).toBeEnabled();
		fireEvent.click(theRemoveButton());

		expect(onRemove).toHaveBeenCalledWith([
			{ level: 1, id: 11 },
			{ level: 1, id: 12 },
		]);
		await waitFor(() => expect(theRemoveButton()).toBeDisabled());
		finishTheRemoval();
		await waitFor(() => expect(onClose).toHaveBeenCalledTimes(1));
	});

	it("keeps the dialog open when the removal fails, reads the units again and lets it be tried again", async () => {
		const onRemove = vi
			.fn()
			.mockRejectedValueOnce(new Error("changed meanwhile"))
			.mockResolvedValueOnce(undefined);
		const { onClose, getReaders } = openTheDialog(
			() => Promise.resolve([squadA]),
			onRemove,
		);

		await screen.findByText("Squad A");
		fireEvent.click(theRemoveButton());

		expect(await screen.findByText(COULD_NOT_SAVE)).toBeInTheDocument();
		expect(onClose).not.toHaveBeenCalled();
		await waitFor(() => expect(getReaders).toHaveBeenCalledTimes(2));
		await waitFor(() => expect(theRemoveButton()).toBeEnabled());

		fireEvent.click(theRemoveButton());

		await waitFor(() => expect(onClose).toHaveBeenCalledTimes(1));
		expect(screen.queryByText(COULD_NOT_SAVE)).not.toBeInTheDocument();
	});

	it("no longer shows or removes for the units it read before when they cannot be read again", async () => {
		const readers = vi
			.fn<() => Promise<IUnitReading[]>>()
			.mockResolvedValueOnce([squadA])
			.mockRejectedValue(new Error("down"));
		openTheDialog(
			readers,
			vi.fn().mockRejectedValue(new Error("changed meanwhile")),
		);

		await screen.findByText("Squad A");
		fireEvent.click(theRemoveButton());

		expect(
			await screen.findByText("The Squads that read it couldn't be loaded."),
		).toBeInTheDocument();
		expect(screen.getByText(COULD_NOT_SAVE)).toBeInTheDocument();
		expect(screen.queryByText("Squad A")).not.toBeInTheDocument();
		expect(theRemoveButton()).toBeDisabled();
	});
});
