import { useQueryClient } from "@tanstack/react-query";
import { retriesUnlessFinal } from "./reportReadFailures";

/** How a read of reports is retried: as often as the app retries any read, but never when the answer would not change. */
export const useRetryUnlessFinal = () =>
	retriesUnlessFinal(useQueryClient().getDefaultOptions().queries?.retry);
