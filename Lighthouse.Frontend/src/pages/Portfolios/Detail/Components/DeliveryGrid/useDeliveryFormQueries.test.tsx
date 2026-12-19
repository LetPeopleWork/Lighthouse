import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../../../models/Portfolio/Portfolio";
import { ApiServiceContext } from "../../../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockDeliveryService,
	createMockFeatureService,
} from "../../../../../tests/MockApiServiceProvider";
import { JIRA_RELEASE_SOURCE } from "./DeliverySourceTabFixture";
import {
	useDialogFeatureList,
	useDialogRuleSchema,
} from "./useDeliveryFormQueries";
import { useDeliverySourceOptions } from "./useDeliverySourceOptions";

/**
 * What the dialog keeps in the query cache is keyed by the upper unit it asked about, so two units on
 * different levels never share an answer and a late answer for an old opening never lands.
 */

const deliveryService = createMockDeliveryService();
const featureService = createMockFeatureService();

const anUpperUnit = (id: number) => {
	const unit = new Portfolio();
	unit.id = id;
	unit.features = [{ id: 5, name: "Feature 5" }] as Portfolio["features"];
	return unit;
};

const inAFreshCache = () => {
	const queryClient = new QueryClient();
	const context = createMockApiServiceContext({
		deliveryService,
		featureService,
	});
	const wrapper = ({ children }: { children: ReactNode }) => (
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider value={context}>
				{children}
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);
	const keys = () =>
		queryClient
			.getQueryCache()
			.getAll()
			.map((query) => query.queryKey);
	return { wrapper, keys };
};

beforeEach(() => {
	vi.clearAllMocks();
	vi.mocked(featureService.getFeaturesByIds).mockResolvedValue([]);
	vi.mocked(deliveryService.getRuleSchema).mockResolvedValue({
		fields: [],
	} as never);
	vi.mocked(deliveryService.getDeliverySourceOptions).mockResolvedValue([]);
});

describe("the dialog's cache keys name the upper unit they were asked about", () => {
	it("the Feature list of the Manual tab", async () => {
		const { wrapper, keys } = inAFreshCache();

		const { result } = renderHook(
			() =>
				useDialogFeatureList({
					upperUnit: anUpperUnit(31),
					isOpen: true,
					opening: 2,
				}),
			{ wrapper },
		);

		await waitFor(() => expect(result.current.status).toBe("ready"));
		expect(keys()).toEqual([["deliveryDialogFeatures", "upper-unit", 31, 2]]);
	});

	it("the fields a rule may test, and the schema is asked of that unit", async () => {
		const { wrapper, keys } = inAFreshCache();

		const { result } = renderHook(
			() =>
				useDialogRuleSchema({
					upperUnitId: 31,
					isOpen: true,
					opening: 2,
					verdict: "premium",
					ruleTabShowing: true,
				}),
			{ wrapper },
		);

		await waitFor(() => expect(result.current.status).toBe("ready"));
		expect(keys()).toEqual([["deliveryRuleSchema", "upper-unit", 31, 2]]);
		expect(deliveryService.getRuleSchema).toHaveBeenCalledWith(31);
	});

	it("the entries of each offered source, and each is asked of that unit", async () => {
		const { wrapper, keys } = inAFreshCache();

		const { result } = renderHook(
			() =>
				useDeliverySourceOptions({
					upperUnitId: 31,
					isOpen: true,
					opening: 2,
					offeredSources: [JIRA_RELEASE_SOURCE],
					verdict: "premium",
				}),
			{ wrapper },
		);

		await waitFor(() =>
			expect(result.current(JIRA_RELEASE_SOURCE.key).status).toBe("ready"),
		);
		expect(keys()).toEqual([
			["deliverySourceOptions", "upper-unit", 31, JIRA_RELEASE_SOURCE.key, 2],
		]);
		expect(deliveryService.getDeliverySourceOptions).toHaveBeenCalledWith(
			31,
			JIRA_RELEASE_SOURCE.key,
		);
	});
});
