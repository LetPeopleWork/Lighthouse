import { useQuery } from "@tanstack/react-query";
import { useContext } from "react";
import type { IDeliverySource } from "../../../../../models/Delivery/DeliverySource";
import { ApiServiceContext } from "../../../../../services/Api/ApiServiceContext";
import { askedAfreshQueryOptions } from "./askedAfreshQueryOptions";

/** Where the Portfolio's answer about the delivery sources its connection offers stands. */
export interface DeliverySourcesQuery {
	status: "pending" | "error" | "success";
	data: IDeliverySource[] | undefined;
	refetch: () => Promise<unknown>;
}

/**
 * The one answer the Deliveries page and the Delivery dialog both read, so opening the dialog does not
 * ask the server again for what the page already holds.
 */
export function useDeliverySources(upperUnitId: number): DeliverySourcesQuery {
	const { deliveryService } = useContext(ApiServiceContext);

	const { status, data, refetch } = useQuery({
		...askedAfreshQueryOptions,
		queryKey: ["deliverySources", "upper-unit", upperUnitId] as const,
		queryFn: () => deliveryService.getDeliverySources(upperUnitId),
	});

	return { status, data, refetch };
}
