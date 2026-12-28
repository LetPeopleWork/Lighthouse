import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, within } from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { describe, expect, it, vi } from "vitest";
import type { ICumulativeStateTimeResponse } from "../../../../models/Metrics/CumulativeStateTime";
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

vi.mock(
	"../../../../components/Common/Charts/CumulativeStateTimeChart",
	() => ({
		default: ({
			data,
			onBarClick,
			pickerSlot,
		}: {
			data: ICumulativeStateTimeResponse;
			onBarClick: (state: string) => void;
			pickerSlot: React.ReactNode;
		}) => (
			<>
				<output>{data.states[0].totalDays.toFixed(2)}</output>
				<button type="button" onClick={() => onBarClick("In Progress")}>
					Open the In Progress bar
				</button>
				{pickerSlot}
			</>
		),
	}),
);

vi.mock(
	"../../../../components/Common/Charts/CumulativeStateTimeItemPicker",
	() => ({
		default: ({
			onSelectionChange,
		}: {
			onSelectionChange: (itemIds: number[]) => void;
		}) => (
			<button type="button" onClick={() => onSelectionChange([10071])}>
				Narrow to one item
			</button>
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

function TheChart() {
	const chart = useTimePerStateChart(unit, range);
	return (
		<>
			<p data-testid="rating">{chart.header?.tipText}</p>
			{chart.body}
		</>
	);
}

function openTheChart() {
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => ({
		data: replyTo(questionIn(config)),
		status: 200,
		statusText: "",
		headers: {},
		config,
	}));
	render(
		<QueryClientProvider client={new QueryClient()}>
			<TheChart />
		</QueryClientProvider>,
	);
}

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

	it("keeps the rating of every item while chosen items narrow what is drawn", async () => {
		openTheChart();
		const rating = () => screen.getByTestId("rating").textContent;
		const drawn = () => screen.getByRole("status").textContent;
		await screen.findByRole("button", { name: "Narrow to one item" });
		const [ratingOfEveryItem, drawnForEveryItem] = [rating(), drawn()];

		fireEvent.click(screen.getByRole("button", { name: "Narrow to one item" }));

		await vi.waitFor(() => expect(drawn()).not.toBe(drawnForEveryItem));
		expect(rating()).toBe(ratingOfEveryItem);
	});
});
