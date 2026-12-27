import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createElement, type ReactNode } from "react";
import type { ChartUnit } from "../modules/flow-metrics/charts/chartUnit";
import type { DayRange } from "../modules/flow-metrics/reads/metricRead";
import {
	ApiServiceContext,
	type IApiServiceContext,
} from "../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "./MockApiServiceProvider";

export const leafUnit: ChartUnit = {
	level: 1,
	number: 7,
	updatedAt: 1,
	itemsWord: "Stories",
	hasThroughputFilter: true,
	wipLimit: 4,
};
export const upperUnit: ChartUnit = { ...leafUnit, level: 2 };

export const january: DayRange = { from: "2026-01-01", to: "2026-01-10" };
export const february: DayRange = { from: "2026-02-01", to: "2026-02-10" };

/** Everything a chart of the flow metrics looks for around it. */
export const surroundings = (
	client: QueryClient = new QueryClient(),
	services: Partial<IApiServiceContext> = {},
) =>
	function Surroundings({ children }: { readonly children: ReactNode }) {
		return createElement(
			QueryClientProvider,
			{ client },
			createElement(
				ApiServiceContext.Provider,
				{ value: createMockApiServiceContext(services) },
				children,
			),
		);
	};
