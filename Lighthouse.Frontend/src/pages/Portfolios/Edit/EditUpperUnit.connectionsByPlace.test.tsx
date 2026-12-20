import { screen, waitFor } from "@testing-library/react";
import { BrowserRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	ApiServiceContext,
	type IApiServiceContext,
} from "../../../services/Api/ApiServiceContext";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import EditUpperUnit from "./EditUpperUnit";

const address = vi.hoisted(() => ({
	params: {} as { id?: string; level?: string },
}));
vi.mock("react-router", async () => ({
	...(await vi.importActual("react-router")),
	useParams: () => address.params,
}));

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({ status: "ready", canCreatePortfolio: true }),
}));

const offered = vi.hoisted(() => ({
	load: undefined as undefined | (() => Promise<unknown[]>),
}));

vi.mock(
	"../../../components/Common/ProjectSettings/ModifyUpperUnitSettings",
	() => ({
		default: (props: { getWorkTrackingSystems: () => Promise<unknown[]> }) => {
			offered.load = props.getWorkTrackingSystems;
			return <div>the edit form</div>;
		},
	}),
);

/** Levels whose ids are not their places: a level was removed and another added back. */
const levels: ILevel[] = [
	{ level: 1, ordinal: 1, unitSingular: "Squad", unitPlural: "Squads" },
	{
		level: 3,
		ordinal: 2,
		unitSingular: "Initiative",
		unitPlural: "Initiatives",
	},
	{ level: 5, ordinal: 3, unitSingular: "Program", unitPlural: "Programs" },
].map((each) => ({
	...each,
	itemSingular: "Work Item",
	itemPlural: "Work Items",
}));

const connectionReaching = (id: number, highestFillablePlace: number | null) =>
	new WorkTrackingSystemConnection({
		id,
		name: `Connection ${id}`,
		workTrackingSystem: "Jira",
		options: [],
		highestFillablePlace,
	});

const editTheUnitOnLevel = async (level: string) => {
	address.params = { id: "7", level };
	const context = {
		unitService: {},
		settingsService: {},
		teamService: { getTeams: vi.fn() },
		levelService: { getLevels: vi.fn().mockResolvedValue(levels) },
		workTrackingSystemService: {
			getConfiguredWorkTrackingSystems: vi
				.fn()
				.mockResolvedValue([
					connectionReaching(1, null),
					connectionReaching(2, 2),
				]),
		},
	} as unknown as IApiServiceContext;
	renderWithQueryClient(
		<BrowserRouter>
			<ApiServiceContext.Provider value={context}>
				<EditUpperUnit />
			</ApiServiceContext.Provider>
		</BrowserRouter>,
	);
	await screen.findByText("the edit form");
	await waitFor(() => expect(offered.load).toBeDefined());
	const load = offered.load ?? (() => Promise.resolve([]));
	return ((await load()) as IWorkTrackingSystemConnection[]).map(
		(each) => each.id,
	);
};

describe("the connections the edit form offers, by the place of the level", () => {
	beforeEach(() => {
		offered.load = undefined;
	});

	it("offers a connection that reaches the second place on the level that sits there, whatever its id", async () => {
		expect(await editTheUnitOnLevel("3")).toEqual([1, 2]);
	});

	it("refuses that connection on the level above, whatever its id", async () => {
		expect(await editTheUnitOnLevel("5")).toEqual([1]);
	});
});
