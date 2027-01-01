import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	act,
	fireEvent,
	render,
	renderHook,
	screen,
	waitFor,
} from "@testing-library/react";
import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { createElement, type ReactNode } from "react";
import { beforeEach, expect, it, vi } from "vitest";
import { TerminologyConfiguration } from "../../components/TerminologyConfiguration";
import { useBehaviourSettings } from "../../hooks/useBehaviourSettings";
import { useFeatureOrdering } from "../../hooks/useFeatureOrdering";
import { useUpdateAll } from "../../hooks/useUpdateAll";
import RefreshSettingUpdater from "../../pages/Settings/Refresh/RefreshSettingUpdater";
import {
	ApiServiceContext,
	getApiServices,
} from "../../services/Api/ApiServiceContext";
import {
	TerminologyProvider,
	useTerminology,
} from "../../services/TerminologyContext";

// Stands in for the server at the last step before the network, so the question and the reading of the answer are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

interface Sent {
	query: string;
	variables: Record<string, unknown>;
}

const blocked = {
	key: "blocked",
	value: "Impeded",
	defaultValue: "Blocked",
	description: "Term used when an item cannot move",
	namesALevel: false,
};

const ordering = {
	key: "FeatureOrdering",
	name: "Own the order",
	description: "Who orders the Features",
	enabled: true,
	isPremium: false,
	isPreview: false,
};

const squads = {
	level: 1,
	ordinal: 1,
	unitSingular: "Squad",
	unitPlural: "Squads",
	itemSingular: "Story",
	itemPlural: "Stories",
};

const asked: Sent[] = [];
let readsFail = false;
let refused = false;
let orderingOn = true;

const answerTo = ({ query }: Sent) => {
	const change =
		/\b(saveTerminology|setOptionalFeature|setDataFreshness|refreshEveryUnit)\b/.exec(
			query,
		)?.[1];
	if (change) {
		const refusal = refused
			? { reason: "NOT_PREMIUM", message: "Premium is needed." }
			: null;
		return { data: { [change]: { refusal } } };
	}
	if (/\blevels\b/.test(query)) {
		return { data: { levels: [squads] } };
	}
	if (readsFail) {
		return { errors: [{ message: "Unexpected Execution Error" }] };
	}
	return {
		data: {
			...(/\bterminology\b/.test(query) && { terminology: [blocked] }),
			...(/\boptionalFeatures\b/.test(query) && {
				optionalFeatures: [{ ...ordering, enabled: orderingOn }],
			}),
			...(/\bdataFreshness\b/.test(query) && {
				dataFreshness: [{ level: 1, maxAgeMinutes: 240 }],
			}),
		},
	};
};

const restAnswers: Record<string, unknown> = {
	"/license": {
		hasLicense: true,
		isValid: true,
		canUsePremiumFeatures: true,
	},
};

beforeEach(() => {
	asked.length = 0;
	readsFail = false;
	refused = false;
	orderingOn = true;
	server.mockImplementation((config: InternalAxiosRequestConfig) => {
		const answer = {
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		};
		if (config.url === "/graphql") {
			const sent: Sent = JSON.parse(config.data);
			asked.push(sent);
			return Promise.resolve({
				...answer,
				data: JSON.stringify(answerTo(sent)),
			});
		}
		const known = restAnswers[config.url ?? ""];
		if (known) {
			return Promise.resolve({ ...answer, data: JSON.stringify(known) });
		}
		return Promise.reject(
			new AxiosError("Not found", "ERR_BAD_REQUEST", config, null, {
				...answer,
				status: 404,
				data: "",
			}),
		);
	});
});

const sentFor = (field: string) =>
	asked.filter(({ query }) => new RegExp(`\\b${field}\\b`).test(query));

const theApp = () => {
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	const services = {
		...getApiServices(),
		updateSubscriptionService: {
			...getApiServices().updateSubscriptionService,
			getGlobalUpdateStatus: async () => ({
				hasActiveUpdates: false,
				activeCount: 0,
			}),
			subscribeToAllUpdates: async () => {},
			unsubscribeFromAllUpdates: async () => {},
		},
	};
	const wrapper = ({ children }: { children?: ReactNode }) =>
		createElement(
			QueryClientProvider,
			{ client: queryClient },
			createElement(
				ApiServiceContext.Provider,
				{ value: services },
				createElement(TerminologyProvider, null, children),
			),
		);
	return { queryClient, wrapper };
};

it("shows the organisation's own words, kept as long as before", async () => {
	const { queryClient, wrapper } = theApp();

	const { result } = renderHook(() => useTerminology(), { wrapper });

	await waitFor(() =>
		expect(result.current.getTerm("blocked")).toBe("Impeded"),
	);
	const kept = queryClient
		.getQueryCache()
		.find({ queryKey: ["terminology-database"] });
	expect(kept?.state.data).toEqual([expect.objectContaining(blocked)]);
	expect(kept?.observers[0]?.options.staleTime).toBe(5 * 60 * 1000);
	expect(kept?.options.gcTime).toBe(24 * 60 * 60 * 1000);
});

it("shows the built-in words when the organisation's words cannot be read", async () => {
	readsFail = true;
	const { wrapper } = theApp();

	const { result } = renderHook(() => useTerminology(), { wrapper });

	await waitFor(() => expect(result.current.error).not.toBeNull());
	expect(result.current.getTerm("blocked")).toBe("Blocked");
	expect(sentFor("terminology")).toHaveLength(1);
});

const saveAChangedWord = async () => {
	const { wrapper } = theApp();
	render(createElement(TerminologyConfiguration), { wrapper });
	fireEvent.change(await screen.findByDisplayValue("Impeded"), {
		target: { value: "Stuck" },
	});
	fireEvent.click(screen.getByText("Save Configuration"));
};

it("saves a changed word", async () => {
	await saveAChangedWord();

	await screen.findByText("Terminology configuration updated successfully");
	expect(sentFor("saveTerminology").map(({ variables }) => variables)).toEqual([
		{ terms: [{ key: "blocked", value: "Stuck" }] },
	]);
});

it("says a word was not saved when the change is refused", async () => {
	refused = true;

	await saveAChangedWord();

	await screen.findByText("Failed to save terminology configuration");
	expect(sentFor("saveTerminology")).toHaveLength(1);
	expect(
		screen.queryByText("Terminology configuration updated successfully"),
	).toBeNull();
});

const theOrderingSwitch = async () => {
	const { wrapper } = theApp();
	const { result } = renderHook(() => useBehaviourSettings([ordering.key]), {
		wrapper,
	});
	const shown = () => {
		const state = result.current;
		if (state.status !== "ready") {
			throw new Error(`The switches are ${state.status}.`);
		}
		return state;
	};
	await waitFor(() => expect(shown().settings[0]?.enabled).toBe(true));
	return shown;
};

it.each([
	["stays off when the server accepts it", false, false],
	["goes back when the server refuses it", true, true],
])("a switch turned off %s", async (_, isRefused, stillOn) => {
	const shown = await theOrderingSwitch();
	refused = isRefused;

	await act(() => shown().toggle(shown().settings[0]));

	expect(
		sentFor("setOptionalFeature").map(({ variables }) => variables),
	).toEqual([{ key: ordering.key, enabled: false }]);
	await waitFor(() => expect(shown().settings[0]?.enabled).toBe(stillOn));
});

it("orders the Features as the switch says, on and then off", async () => {
	const { wrapper } = theApp();

	const { result } = renderHook(() => useFeatureOrdering(), { wrapper });

	await waitFor(() => expect(result.current.policy).toBe("ManualOrder"));
	orderingOn = false;
	await act(() => result.current.refresh());
	expect(result.current.policy).toBe("SourceOrder");
});

it.each([
	["keeps the new value when the server accepts it", false, "30"],
	["goes back to the stored value when the server refuses it", true, "240"],
])("a changed freshness %s", async (_, isRefused, shownAfter) => {
	refused = isRefused;
	const { wrapper } = theApp();
	render(createElement(RefreshSettingUpdater), { wrapper });
	const minutes = await screen.findByLabelText("Squads freshness in minutes");
	expect(minutes).toHaveProperty("value", "240");

	fireEvent.change(minutes, { target: { value: "30" } });
	await act(() => {
		fireEvent.blur(minutes);
		return Promise.resolve();
	});

	await waitFor(() =>
		expect(screen.getByLabelText("Squads freshness in minutes")).toHaveProperty(
			"value",
			shownAfter,
		),
	);
	expect(sentFor("setDataFreshness").map(({ variables }) => variables)).toEqual(
		[{ level: 1, maxAgeMinutes: 30 }],
	);
});

it.each([
	["shows no failure when the server accepts it", false],
	["shows a failure when the server refuses it", true],
])("updating every unit %s", async (_, isRefused) => {
	refused = isRefused;
	const { wrapper } = theApp();
	const { result } = renderHook(() => useUpdateAll(), { wrapper });

	await act(() => result.current.handleUpdateAll());

	expect(sentFor("refreshEveryUnit")).toHaveLength(1);
	expect(result.current.hasError).toBe(isRefused);
});
