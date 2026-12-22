import { render, screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import type { IBaseSettings } from "../../../models/Common/BaseSettings";
import { createMockTeamSettings } from "../../../tests/TestDataProvider";
import ConnectionDefaultFieldSelect from "./ConnectionDefaultFieldSelect";

it("says None where the level's default a Team follows is not set", () => {
	render(
		<ConnectionDefaultFieldSelect
			label="Estimation Field"
			settings={
				{
					...createMockTeamSettings(),
					workTrackingSystem: "Jira",
				} as IBaseSettings
			}
			connection={null}
			theDefault="estimationForTeams"
			defaultNameTheSettingsCarry={null}
			source="ConnectionDefault"
			ownField={null}
			additionalFieldDefinitions={[]}
			onFollow={vi.fn()}
			onOwn={vi.fn()}
		/>,
	);

	expect(
		screen.getByRole("combobox", { name: "Estimation Field" }),
	).toHaveTextContent("Level default (None)");
});
