import type { InternalAxiosRequestConfig } from "axios";

/** Whether a stand-in for the server was asked for the organisation's levels. */
export const asksForLevels = ({ url, data }: InternalAxiosRequestConfig) =>
	url?.endsWith("/graphql") === true && /\bquery Levels\b/.test(data);
