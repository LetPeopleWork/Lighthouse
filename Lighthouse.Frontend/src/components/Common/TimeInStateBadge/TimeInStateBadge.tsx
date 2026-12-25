import { Box, Tooltip } from "@mui/material";
import type React from "react";
import type {
	IStaleReason,
	IWorkItem,
	StaleReasonKind,
} from "../../../models/WorkItem";
import { daysBothEndsCounted } from "../../../utils/date/age";
import { formatLocalDate } from "../../../utils/date/localDate";

type TimeInStateBadgeProps = {
	currentStateEnteredDay: string | null;
	currentStateName: string;
	now?: Date;
	isStale?: boolean;
	staleReasons?: IStaleReason[];
};

export const daysInState = (
	currentStateEnteredDay: string | null,
	now: Date = new Date(),
): number =>
	currentStateEnteredDay === null
		? 0
		: daysBothEndsCounted(currentStateEnteredDay, formatLocalDate(now));

export const daysInStateOf = (item: IWorkItem, now?: Date): number =>
	daysInState(item.currentStateEnteredDay ?? null, now);

const knownReasonKinds: ReadonlySet<StaleReasonKind> = new Set([
	"TimeInState",
	"BlockedDuration",
	"TimeInStateWhileBlocked",
]);

const describeReason = (reason: IStaleReason, stateName: string): string =>
	reason.kind === "BlockedDuration"
		? `Blocked ${reason.days}d`
		: `${reason.days}d in ${reason.stateName ?? stateName}`;

const TimeInStateBadge: React.FC<TimeInStateBadgeProps> = ({
	currentStateEnteredDay,
	currentStateName,
	now = new Date(),
	isStale = false,
	staleReasons = [],
}) => {
	if (currentStateEnteredDay === null) {
		return <span>—</span>;
	}

	const days = daysInState(currentStateEnteredDay, now);
	const label = `${days}d in ${currentStateName}`;

	if (isStale) {
		const reasons = staleReasons
			.filter((reason) => knownReasonKinds.has(reason.kind))
			.map((reason) => describeReason(reason, currentStateName))
			.join("; ");
		const tooltip = `${label} — ${reasons}`;

		return (
			<Tooltip title={tooltip} placement="top">
				<Box
					component="span"
					data-testid="time-in-state-stale"
					aria-label={tooltip}
					sx={{ color: "error.main" }}
				>
					{label}
				</Box>
			</Tooltip>
		);
	}

	return <span>{label}</span>;
};

export default TimeInStateBadge;
