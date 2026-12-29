import { screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import type { Team } from "../../../models/Team/Team";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { actAndSettle } from "../../../tests/actAndSettle";
import {
	createMockApiServiceContext,
	createMockUnitService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import TeamForecastView from "./TeamForecastView";

vi.mock("../../../services/Api/askGraphQl", async (importOriginal) => ({
	...(await importOriginal<object>()),
	// No check here depends on an answer of the server, and no test may ask a real one.
	askGraphQl: () => new Promise(() => {}),
}));

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => key,
		isLoading: false,
		error: null,
		refetchTerminology: () => {},
	}),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		canUseNewItemForecaster: true,
		newItemForecasterTooltip: "",
		isLoading: false,
		licenseStatus: {
			hasLicense: true,
			isValid: true,
			canUsePremiumFeatures: true,
		},
	}),
}));

const viewOf = (team: Team, unitService = createMockUnitService()) => {
	unitService.getUnitSettings = vi.fn().mockResolvedValue({});
	const context = createMockApiServiceContext({
		unitService,
		forecastService: {
			runManualForecast: vi.fn(),
			runItemPrediction: vi.fn(),
			runBacktest: vi.fn(),
			runRealityCheck: vi.fn(),
		},
	});
	return {
		unitService,
		element: (
			<SnackbarErrorHandler>
				<ApiServiceContext.Provider value={context}>
					<TeamForecastView team={team} />
				</ApiServiceContext.Provider>
			</SnackbarErrorHandler>
		),
	};
};

describe("TeamForecastView reads the leaf unit's settings", () => {
	it("asks the settings of the leaf unit it shows", async () => {
		const { unitService, element } = viewOf({
			id: 4,
			name: "A",
			workItemTypes: [],
		} as unknown as Team);
		render(element);

		await waitFor(() =>
			expect(unitService.getUnitSettings).toHaveBeenCalledWith(
				expect.anything(),
				4,
			),
		);
	});

	it("asks nothing for a leaf unit that has no id yet", async () => {
		const { unitService, element } = viewOf({
			name: "A",
			workItemTypes: [],
		} as unknown as Team);
		render(element);
		await new Promise((resolve) => setTimeout(resolve, 50));

		expect(unitService.getUnitSettings).not.toHaveBeenCalled();
	});

	it("asks again for the settings of the next leaf unit", async () => {
		const { unitService, element } = viewOf({
			id: 4,
			name: "A",
			workItemTypes: [],
		} as unknown as Team);
		const view = render(element);
		await waitFor(() => expect(unitService.getUnitSettings).toHaveBeenCalled());

		const next = viewOf(
			{ id: 9, name: "B", workItemTypes: [] } as unknown as Team,
			unitService,
		);
		view.rerender(next.element);

		await waitFor(() =>
			expect(unitService.getUnitSettings).toHaveBeenCalledWith(
				expect.anything(),
				9,
			),
		);
	});
});

/** The settings of each leaf unit, answered or refused when the test says so. */
const settingsAnsweredByHand = () => {
	const questions = new Map<
		number,
		{ answer: (settings: object) => void; fail: () => void }
	>();
	const unitService = createMockUnitService();
	const getUnitSettings = vi.fn(
		(_level: number, id: number) =>
			new Promise((resolve, reject) => {
				questions.set(id, {
					answer: resolve,
					fail: () => reject(new Error("no settings")),
				});
			}),
	);
	const pageOf = (id: number) => {
		const { element } = viewOf(
			{ id, name: `Unit ${id}`, workItemTypes: [] } as unknown as Team,
			unitService,
		);
		unitService.getUnitSettings =
			getUnitSettings as typeof unitService.getUnitSettings;
		return element;
	};
	const settle =
		(step: (question: ReturnType<typeof questions.get>) => void) =>
		(id: number) =>
			actAndSettle(() => step(questions.get(id)));
	return {
		pageOf,
		answerWithFilter: settle((question) =>
			question?.answer({
				forecastFilterRuleSetJson: JSON.stringify({
					conditions: [{ fieldKey: "workitem.type" }],
				}),
			}),
		),
		answerWithoutFilter: settle((question) => question?.answer({})),
		fail: settle((question) => question?.fail()),
	};
};

const filterOffered = () =>
	screen.queryAllByLabelText(/^Use filtered/).length > 0;

describe("TeamForecastView offers to leave the forecast filter out", () => {
	it("only once the settings have answered", async () => {
		const settings = settingsAnsweredByHand();
		render(settings.pageOf(4));
		expect(filterOffered()).toBe(false);

		await settings.answerWithFilter(4);

		expect(filterOffered()).toBe(true);
	});

	it("not for the next leaf unit when the previous one answers late", async () => {
		const settings = settingsAnsweredByHand();
		const view = render(settings.pageOf(4));
		view.rerender(settings.pageOf(9));
		await settings.answerWithoutFilter(9);

		await settings.answerWithFilter(4);

		expect(filterOffered()).toBe(false);
	});

	it("still for the next leaf unit when the previous one fails late", async () => {
		const settings = settingsAnsweredByHand();
		const view = render(settings.pageOf(4));
		view.rerender(settings.pageOf(9));
		await settings.answerWithFilter(9);

		await settings.fail(4);

		expect(filterOffered()).toBe(true);
	});

	it("no longer when the settings of the next leaf unit cannot be read", async () => {
		const settings = settingsAnsweredByHand();
		const view = render(settings.pageOf(4));
		await settings.answerWithFilter(4);
		view.rerender(settings.pageOf(9));

		await settings.fail(9);

		expect(filterOffered()).toBe(false);
	});
});
