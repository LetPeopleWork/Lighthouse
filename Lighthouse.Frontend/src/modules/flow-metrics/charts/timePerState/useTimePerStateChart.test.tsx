import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, within } from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ICumulativeStateTimeResponse } from "../../../../models/Metrics/CumulativeStateTime";
import WidgetShell, {
	COULD_NOT_LOAD_MESSAGE,
} from "../../../../pages/Common/MetricsView/WidgetShell";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { deferred } from "../../../../tests/HeldMetricsService";
import {
	answerTo,
	askedIn,
	type Question,
	questionIn,
} from "../../../../tests/timeAndBlockedServer";
import {
	cellText,
	columnsShown,
} from "../../../../tests/WorkItemsDialogTestKit";
import type { ChartUnit } from "../chartUnit";
import { useTimePerStateChart } from "./useTimePerStateChart";

const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock("../../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		status: "ready",
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

vi.mock(
	"../../../../components/Common/Charts/CumulativeStateTimeChart",
	() => ({
		default: ({
			data,
			onBarClick,
			waitStates,
			stateMappings,
			completionFilterEnabled,
			scopeSlot,
			pickerSlot,
		}: {
			data: ICumulativeStateTimeResponse;
			onBarClick: (state: string) => void;
			waitStates: string[];
			stateMappings: { name: string }[];
			completionFilterEnabled: boolean;
			scopeSlot: React.ReactNode;
			pickerSlot: React.ReactNode;
		}) => (
			<>
				<p data-testid="drawn">
					{data.states.map((row) => row.totalDays.toFixed(2)).join(",")}
				</p>
				<p data-testid="waiting">{waitStates.join(",")}</p>
				<p data-testid="mappings">
					{stateMappings.map((mapping) => mapping.name).join(",")}
				</p>
				<p data-testid="completion-filter">{String(completionFilterEnabled)}</p>
				<button type="button" onClick={() => onBarClick("In Progress")}>
					Open the In Progress bar
				</button>
				{scopeSlot}
				{pickerSlot}
			</>
		),
	}),
);

vi.mock(
	"../../../../components/Common/Charts/CumulativeStateTimeScopeControl",
	() => ({
		default: ({
			onScopeChange,
		}: {
			onScopeChange: (definitionId: number) => void;
		}) => (
			<button type="button" onClick={() => onScopeChange(4)}>
				Count up to review
			</button>
		),
	}),
);

vi.mock(
	"../../../../components/Common/Charts/CumulativeStateTimeItemPicker",
	() => ({
		default: ({
			candidates,
			onOpen,
			onSelectionChange,
		}: {
			candidates: { referenceId: string }[];
			onOpen: () => void;
			onSelectionChange: (itemIds: number[]) => void;
		}) => (
			<>
				<p data-testid="offered">
					{candidates.map((candidate) => candidate.referenceId).join(",")}
				</p>
				<button type="button" onClick={onOpen}>
					Open the picker
				</button>
				<button type="button" onClick={() => onSelectionChange([10071])}>
					Narrow to one item
				</button>
			</>
		),
	}),
);

const unit: ChartUnit = {
	level: 1,
	number: 7,
	updatedAt: 1,
	itemsWord: "Work Items",
	hasThroughputFilter: false,
	wipLimit: undefined,
};
const range = { from: "2026-09-22", to: "2026-09-30" };
const laterRange = { from: "2026-10-01", to: "2026-10-09" };

/** The sample, with a number of days for the listed item that has to be rounded. */
const replyTo = (question: Question) => {
	const answered = answerTo(question);
	if (askedIn(question)[0].name !== "timeInState") return answered;
	const list = (
		answered as {
			data: {
				unit: { flowMetrics: { timeInState: { items: { days: number }[] } } };
			};
		}
	).data.unit.flowMetrics.timeInState;
	list.items = [{ ...list.items[0], days: 2.54 }];
	return answered;
};

function TheChart({ of }: { readonly of: typeof range }) {
	const chart = useTimePerStateChart(
		{
			...unit,
			waitStates: ["Review"],
			stateMappings: [{ name: "Waiting", states: ["Blocked"] }],
		},
		of,
	);
	return (
		<>
			<p data-testid="rating">{chart.header?.tipText}</p>
			<p data-testid="status">{chart.status}</p>
			<WidgetShell
				widgetKey="stateTimeCumulative"
				status={chart.status}
				hasContentToDim={chart.hasContentToDim}
			>
				{chart.body}
			</WidgetShell>
		</>
	);
}

type Asked = ReturnType<typeof askedIn>[number];

/** The server answers with the samples, unless a test decides when an answer arrives. */
function openTheChart(
	heldBack: (asked: Asked) => Promise<void> | undefined = () => undefined,
) {
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const question = questionIn(config);
		await heldBack(askedIn(question)[0]);
		return {
			data: replyTo(question),
			status: 200,
			statusText: "",
			headers: {},
			config,
		};
	});
	const client = new QueryClient();
	const chartOf = (of: typeof range) => (
		<QueryClientProvider client={client}>
			<TheChart of={of} />
		</QueryClientProvider>
	);
	const { rerender } = render(chartOf(range));
	return (of: typeof range) => rerender(chartOf(of));
}

const asked = (name: string, from: string) =>
	server.mock.calls
		.flatMap(([config]) => askedIn(questionIn(config)))
		.filter((part) => part.name === name && part.choices.from === from)
		.map((part) => part.choices);

const textOf = (testId: string) => screen.getByTestId(testId).textContent;
const press = (name: string) =>
	fireEvent.click(screen.getByRole("button", { name }));
const isReady = () =>
	vi.waitFor(() => {
		expect(textOf("status")).toBe("ready");
		expect(screen.getByTestId("drawn")).toBeInTheDocument();
	});

beforeEach(() => {
	server.mockReset();
});

describe("Time per state as a chart of its own", () => {
	it("opens the items of a bar in their loading look, then lists them with their days", async () => {
		openTheChart();

		fireEvent.click(
			await screen.findByRole("button", { name: "Open the In Progress bar" }),
		);

		const dialog = screen.getByRole("dialog");
		expect(within(dialog).getByRole("progressbar")).toBeInTheDocument();
		expect(columnsShown()).toEqual([
			"referenceId",
			"name",
			"type",
			"state",
			"daysContributed",
		]);
		await vi.waitFor(() =>
			expect(within(dialog).queryByRole("progressbar")).toBeNull(),
		);
		expect(
			within(dialog)
				.getAllByRole("row")
				.map((row) => (row as HTMLElement).dataset.id)
				.filter(Boolean),
		).toHaveLength(1);
		expect(cellText("daysContributed", "PAY-10074")).toBe("2.5");
	});

	it("titles the list of a bar by its state and closes it again", async () => {
		openTheChart();

		fireEvent.click(
			await screen.findByRole("button", { name: "Open the In Progress bar" }),
		);
		expect(screen.getByRole("dialog")).toHaveTextContent(
			"Work Items contributing to In Progress",
		);
		fireEvent.keyDown(screen.getByRole("dialog"), { key: "Escape" });

		await vi.waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
	});

	it("keeps the rating of every item while chosen items narrow what is drawn", async () => {
		openTheChart();
		await isReady();
		const ratingOfEveryItem = textOf("rating");
		const drawnForEveryItem = textOf("drawn");
		expect(textOf("completion-filter")).toBe("true");

		press("Narrow to one item");

		await vi.waitFor(() => expect(textOf("drawn")).not.toBe(drawnForEveryItem));
		expect(textOf("rating")).toBe(ratingOfEveryItem);
		expect(textOf("completion-filter")).toBe("false");
	});

	it("narrows by the picked items and the chosen Cycle Time at once", async () => {
		openTheChart();
		await isReady();

		press("Narrow to one item");
		press("Count up to review");

		await vi.waitFor(() =>
			expect(asked("timePerState", range.from)).toContainEqual(
				expect.objectContaining({
					itemIds: [10071],
					definitionId: expect.any(Number),
				}),
			),
		);
	});

	it("draws with the waiting states and state mappings of the unit", async () => {
		openTheChart();
		await isReady();

		expect(textOf("waiting")).toBe("Review");
		expect(textOf("mappings")).toBe("Waiting");
	});

	it.each(["Narrow to one item", "Count up to review"])(
		"dims the drawn picture and keeps its controls while the first choice is on its way: %s",
		async (choice) => {
			const chosen = deferred<void>();
			openTheChart(({ choices }) =>
				choices.itemIds || choices.definitionId ? chosen.promise : undefined,
			);
			await isReady();
			const drawnForEveryItem = textOf("drawn");

			press(choice);

			expect(textOf("status")).toBe("loading");
			expect(
				screen.getByTestId("widget-shell-body-stateTimeCumulative"),
			).toHaveStyle({ opacity: "0.4" });
			expect(textOf("drawn")).toBe(drawnForEveryItem);
			expect(screen.getByRole("button", { name: choice })).toBeInTheDocument();

			await actAndSettle(() => chosen.resolve());

			await isReady();
			expect(textOf("drawn")).not.toBe(drawnForEveryItem);
		},
	);

	it("drops the chosen Cycle Time with the range, and does not bring it back with the old one", async () => {
		const show = openTheChart();
		await isReady();
		const drawnForEveryItem = textOf("drawn");
		press("Count up to review");
		await vi.waitFor(() => expect(textOf("drawn")).not.toBe(drawnForEveryItem));

		show(laterRange);
		await isReady();

		expect(textOf("drawn")).toBe(drawnForEveryItem);
		expect(asked("timePerState", laterRange.from)).not.toEqual([]);
		expect(
			asked("timePerState", laterRange.from).filter((of) => of.definitionId),
		).toEqual([]);

		show(range);
		await isReady();
		expect(textOf("drawn")).toBe(drawnForEveryItem);
	});

	it("counts the chosen items again for a new range, and is loading until then", async () => {
		const later = deferred<void>();
		const show = openTheChart(({ choices }) =>
			choices.itemIds && choices.from === laterRange.from
				? later.promise
				: undefined,
		);
		await isReady();
		press("Narrow to one item");
		await isReady();

		show(laterRange);

		expect(textOf("status")).toBe("loading");
		await vi.waitFor(() =>
			expect(asked("timePerState", laterRange.from)).toContainEqual(
				expect.objectContaining({ itemIds: [10071] }),
			),
		);
		await actAndSettle(() => later.resolve());
		await isReady();
	});

	it("offers the items of a new range only once the picker is opened again", async () => {
		const show = openTheChart();
		await isReady();
		press("Open the picker");
		await vi.waitFor(() => expect(textOf("offered")).not.toBe(""));

		show(laterRange);
		await isReady();

		expect(asked("timePerStateCandidates", laterRange.from)).toEqual([]);
		expect(textOf("offered")).toBe("");
		press("Open the picker");
		await vi.waitFor(() => expect(textOf("offered")).not.toBe(""));
		expect(asked("timePerStateCandidates", laterRange.from)).toHaveLength(1);
	});

	it("stays as it is when the items of the picker cannot be loaded", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		const gone = deferred<void>();
		openTheChart(({ name }) =>
			name === "timePerStateCandidates" ? gone.promise : undefined,
		);
		await isReady();
		const drawnForEveryItem = textOf("drawn");

		press("Open the picker");
		await vi.waitFor(() =>
			expect(asked("timePerStateCandidates", range.from)).toHaveLength(1),
		);
		await actAndSettle(() => gone.reject(new Error("the server is gone")));

		expect(textOf("status")).toBe("ready");
		expect(textOf("drawn")).toBe(drawnForEveryItem);
		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
	});
});
