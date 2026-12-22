import { useQuery } from "@tanstack/react-query";
import { useCallback, useContext, useState } from "react";
import type { IFeature } from "../../../models/Feature";
import type { ItemChildren } from "../../../models/ItemChildren";
import type { IWorkItem } from "../../../models/WorkItem";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { WorkItemsDialogStatus } from "../WorkItemsDialog/WorkItemsDialog";
import { dialogAnswerOf } from "../WorkItemsDialog/workItemsDialogRows";

// Nothing is kept between opens: every open asks again, so a reopen after a failure is a retry.
const childItemsQueryOptions = {
	staleTime: 0,
	gcTime: 0,
	retry: false,
	refetchOnWindowFocus: false,
	refetchOnReconnect: false,
} as const;

const NO_CHILDREN: ItemChildren = { items: [], hiddenCount: 0 };

export interface FeatureChildItems {
	readonly selectedFeature: IFeature | null;
	readonly items: IWorkItem[];
	/** How many more there are that the reader may not open; zero until the answer is there. */
	readonly hiddenCount: number;
	readonly status: WorkItemsDialogStatus;
	readonly show: (feature: IFeature) => void;
	readonly close: () => void;
}

export function useFeatureChildItems(): FeatureChildItems {
	const { featureService } = useContext(ApiServiceContext);
	const [selectedFeature, setSelectedFeature] = useState<IFeature | null>(null);
	const featureId = selectedFeature?.id ?? null;

	const query = useQuery({
		...childItemsQueryOptions,
		queryKey: ["features", "childItems", featureId] as const,
		queryFn: () => featureService.getFeatureWorkItems(featureId ?? 0),
		enabled: featureId !== null,
	});

	const { status, answer } = dialogAnswerOf(query);
	const { items, hiddenCount } = answer ?? NO_CHILDREN;
	const close = useCallback(() => setSelectedFeature(null), []);

	return {
		selectedFeature,
		items,
		hiddenCount,
		status,
		show: setSelectedFeature,
		close,
	};
}
