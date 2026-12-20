import { useContext, useEffect, useState } from "react";
import { trackersFillingEveryLevel } from "../models/WorkTracking/levelReach";
import type { WorkTrackingSystemType } from "../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";

export interface TrackersFillingEveryLevel {
	/** False until the supported trackers have been read or could not be. */
	settled: boolean;
	/** Undefined when they could not be read, so no list is guessed. */
	trackers: WorkTrackingSystemType[] | undefined;
}

/** The supported trackers whose connection fills every level, as the server describes them. */
export function useTrackersFillingEveryLevel(): TrackersFillingEveryLevel {
	const { workTrackingSystemService } = useContext(ApiServiceContext);
	const [read, setRead] = useState<TrackersFillingEveryLevel>({
		settled: false,
		trackers: undefined,
	});

	useEffect(() => {
		let current = true;
		const settle = (trackers: WorkTrackingSystemType[] | undefined) => {
			if (current) setRead({ settled: true, trackers });
		};
		Promise.resolve()
			.then(() => workTrackingSystemService.getWorkTrackingSystems())
			.then((supported) => settle(trackersFillingEveryLevel(supported)))
			.catch((error) => {
				console.error("Error reading the supported trackers", error);
				settle(undefined);
			});
		return () => {
			current = false;
		};
	}, [workTrackingSystemService]);

	return read;
}
