import type { InternalAxiosRequestConfig } from "axios";

/** Whether a stand-in for the server was asked for the organisation's blackout days. */
export const asksForBlackoutDays = ({
	url,
	data,
}: InternalAxiosRequestConfig) =>
	url?.endsWith("/graphql") === true && /\bblackoutPeriods\b/.test(data);
