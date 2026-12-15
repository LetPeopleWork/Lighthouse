import { act, fireEvent, screen } from "@testing-library/react";
import type { ReactElement } from "react";
import { vi } from "vitest";
import type { ILevelDataFreshness } from "../../../models/AppSettings/DataFreshness";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ISettingsService } from "../../../services/Api/SettingsService";
import {
	createMockApiServiceContext,
	createMockSettingsService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import RefreshSettingUpdater from "./RefreshSettingUpdater";

const settingsServiceAnswering = (
	levels: ILevelDataFreshness[],
): ISettingsService => {
	const settingsService = createMockSettingsService();
	vi.mocked(settingsService.getDataFreshness).mockResolvedValue(levels);
	vi.mocked(settingsService.updateDataFreshness).mockResolvedValue();
	return settingsService;
};

const shownWith = (settingsService: ISettingsService): ReactElement => (
	<ApiServiceContext.Provider
		value={createMockApiServiceContext({ settingsService })}
	>
		<RefreshSettingUpdater />
	</ApiServiceContext.Provider>
);

const typeAndLeave = async (field: HTMLElement, value: string) => {
	fireEvent.change(field, { target: { value } });
	fireEvent.blur(field);
	// Lets the save that leaving the field started settle before the test reads the row.
	await act(() => Promise.resolve());
};

describe("The saved freshness values of the refresh settings", () => {
	it("compares a later change with the value saved last, not with the one first loaded", async () => {
		const settingsService = settingsServiceAnswering([
			{ levelId: 1, maxAgeMinutes: 240 },
		]);
		renderWithQueryClient(shownWith(settingsService));

		await typeAndLeave(await screen.findByDisplayValue("240"), "90");
		await typeAndLeave(screen.getByDisplayValue("90"), "240");

		expect(settingsService.updateDataFreshness).toHaveBeenLastCalledWith({
			levelId: 1,
			maxAgeMinutes: 240,
		});
		expect(settingsService.updateDataFreshness).toHaveBeenCalledTimes(2);
	});

	it("shows the values of a new settings service in place of the old ones", async () => {
		const { rerender } = renderWithQueryClient(
			shownWith(settingsServiceAnswering([{ levelId: 1, maxAgeMinutes: 240 }])),
		);
		await screen.findByDisplayValue("240");

		rerender(
			shownWith(settingsServiceAnswering([{ levelId: 1, maxAgeMinutes: 300 }])),
		);

		expect(await screen.findByDisplayValue("300")).toBeInTheDocument();
		expect(screen.queryByDisplayValue("240")).not.toBeInTheDocument();
	});
});
