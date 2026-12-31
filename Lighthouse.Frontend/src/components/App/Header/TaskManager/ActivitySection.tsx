import CancelIcon from "@mui/icons-material/Cancel";
import HourglassEmptyIcon from "@mui/icons-material/HourglassEmpty";
import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import CircularProgress from "@mui/material/CircularProgress";
import IconButton from "@mui/material/IconButton";
import Tooltip from "@mui/material/Tooltip";
import Typography from "@mui/material/Typography";
import { useWords } from "../../../../hooks/useWords";
import { TEAM_LEVEL } from "../../../../models/Mapping/UnitLevel";
import type {
	IUpdateTask,
	IWaitingBehind,
	UpdateTaskType,
} from "../../../../services/UpdateSubscriptionService";

const RUNNING = "Running";

const WAITING = "Queued";

/**
 * What the row says between the click and the instance agreeing the work has stopped. Cancellation is
 * cooperative: the connector only notices at its next checkpoint, which has been measured at eleven
 * seconds against a real tracker, and for that whole window an unchanged row reads as a dead control.
 */
const STOPPING = "Stopping…";

const CANCEL_ALL = "Cancel all";

const CANCELLING_ALL = "Cancelling…";

const CANCEL_ALL_EXPLAINED =
	"Stops everything running or queued, except removals. Scheduled updates carry on as usual.";

const CANCEL_ALL_REFUSED = "Could not cancel. Try again.";

/**
 * Which work can be stopped, by its own Stop or by Cancel all. The instance never stops a removal, so a
 * removal row offers no Stop and keeps saying what it is doing rather than promising a stop that will not come.
 */
const CAN_BE_STOPPED = {
	Team: true,
	Features: true,
	Forecasts: true,
	TeamDelete: false,
	PortfolioDelete: false,
} as const satisfies Record<UpdateTaskType, boolean>;

export const canBeStopped = (task: IUpdateTask): boolean =>
	CAN_BE_STOPPED[task.updateType];

/** What identifies one piece of work across a re-read, so the browser can remember asking to stop it. */
export const taskKey = (task: IUpdateTask): string =>
	`${task.updateType}-${task.id}`;

/**
 * What Lighthouse is doing, and what it is doing it to. Two vocabularies in one sentence: the thing is
 * named in the reader's words, so a tenant who renamed Team to Squad never meets the seeded default
 * here, while the doing is named in Lighthouse's own and is deliberately never looked up - renaming a
 * Portfolio changes what is being worked on, not what is happening to it.
 *
 * The table spells out every update type instead of falling through a catch-all. A catch-all is what
 * put a Portfolio refresh and the forecast it triggers in the same words, and it would do it again to
 * the next kind of work someone adds; written out, that work cannot be added without being described.
 */
const WORK_VERBS = {
	Team: "Refreshing",
	Features: "Refreshing",
	Forecasts: "Forecasting",
	TeamDelete: "Removing",
	PortfolioDelete: "Removing",
} as const satisfies Record<UpdateTaskType, string>;

/**
 * The same doing, said as a thing rather than as an activity, for the clause that explains a wait: a row
 * is behind a refresh, not behind refreshing. Keyed by the verb rather than by the update type so there
 * is still only one place that decides what a kind of work is called - a second table over the same enum
 * is what let a refresh and a forecast drift into the same words in the first place.
 */
const WORK_NOUNS: Record<(typeof WORK_VERBS)[UpdateTaskType], string> = {
	Refreshing: "refresh",
	Forecasting: "forecast",
	Removing: "removal",
};

// Said where a removed unit is gone and its level with it: only the work of a leaf unit says its level by its kind.
const levelOfTask = ({
	level,
	updateType,
}: IUpdateTask): number | undefined => {
	if (level !== undefined && level !== null) {
		return level;
	}
	return updateType === "Team" || updateType === "TeamDelete"
		? TEAM_LEVEL
		: undefined;
};

/** The unit's word and name, or the name alone where the level has no word. */
const useSubjectOf = () => {
	const { unit } = useWords();

	return (task: IUpdateTask): string => {
		const level = levelOfTask(task);
		const word = level === undefined ? undefined : unit(level)?.unitSingular;
		return word ? `${word} '${task.name}'` : `'${task.name}'`;
	};
};

/**
 * What the row is doing, decided once. The word and the drawing are two ways of saying it, and deciding
 * separately in each is how they come to disagree - a row reading "Stopping…" beside a spinner that
 * still means "running" would be worse than either alone.
 *
 * A stop that has been asked for outranks what the instance last said, because the instance has not
 * heard about it yet.
 */
type RowActivity = "stopping" | "running" | "waiting" | "finished";

const activityOf = (task: IUpdateTask, stopping: boolean): RowActivity => {
	if (stopping) {
		return "stopping";
	}

	switch (task.status) {
		case "InProgress":
			return "running";
		case "Queued":
			return "waiting";
		default:
			return "finished";
	}
};

/**
 * What a waiting row is waiting for. Work about some other thing is named, because that name is the
 * difference between a queue moving and a queue stuck. Work about this row's own thing is described
 * instead, because repeating the row's own name back at it reads as a row waiting for itself - every
 * Portfolio refresh ends by triggering a forecast of the same Portfolio, so this is the common case.
 *
 * Whether the two are the same thing is the instance's answer, taken as given. Working it out again here
 * from the row and the holder would be a second decider, and two deciders over one question disagree the
 * moment a re-read brings back half the picture.
 */
const describeWait = (waitingBehind: IWaitingBehind): string =>
	waitingBehind.isSameEntity
		? `its own ${WORK_NOUNS[WORK_VERBS[waitingBehind.updateType]]}`
		: waitingBehind.name;

const describeState = (task: IUpdateTask, activity: RowActivity): string => {
	switch (activity) {
		case "stopping":
			return STOPPING;
		case "running":
			return RUNNING;
		case "waiting":
			return task.waitingBehind
				? `${WAITING} behind ${describeWait(task.waitingBehind)}`
				: WAITING;
		default:
			return task.status;
	}
};

/**
 * Something turning means something is happening, and there is only ever one of those: the queue runs a
 * single piece of work at a time. Three spinners in a column would say three things are under way when
 * one is, so what is waiting gets a mark that means waiting instead.
 *
 * Drawn rather than spelled out, and the word is still in the row beside it — the drawing is what a
 * reader takes in without reading, not a replacement for what it says.
 */
const RowProgress = ({ activity }: { activity: RowActivity }) => {
	switch (activity) {
		case "stopping":
			return <CircularProgress size={16} aria-label={STOPPING} />;
		case "running":
			return <CircularProgress size={16} aria-label={RUNNING} />;
		case "waiting":
			return (
				<HourglassEmptyIcon
					fontSize="small"
					color="disabled"
					titleAccess={WAITING}
				/>
			);
		default:
			return null;
	}
};

interface CancelAllButtonProps {
	tasks: IUpdateTask[];
	cancelling: boolean;
	onCancelAll: () => void;
}

/**
 * One click and no dialog: the operator pressing it is already watching an instance that is too busy, and
 * a confirmation would be one more thing between them and the relief. Nothing it does is lost for good,
 * since the next scheduled update brings everything back.
 */
export const CancelAllButton = ({
	tasks,
	cancelling,
	onCancelAll,
}: Readonly<CancelAllButtonProps>) => {
	if (!cancelling && !tasks.some(canBeStopped)) {
		return null;
	}

	return (
		<Tooltip title={CANCEL_ALL_EXPLAINED} describeChild>
			{/* A disabled button is not an event target, so the tooltip hangs on a wrapper instead. */}
			<span>
				<Button
					size="small"
					disabled={cancelling}
					endIcon={cancelling ? <CircularProgress size={14} /> : undefined}
					onClick={onCancelAll}
				>
					{cancelling ? CANCELLING_ALL : CANCEL_ALL}
				</Button>
			</span>
		</Tooltip>
	);
};

interface ActivitySectionProps {
	tasks: IUpdateTask[];
	/**
	 * The work this browser has asked the instance to stop. It is remembered here rather than reported by
	 * the instance because the instance has nowhere to keep it: the store is not advanced until the work
	 * actually stops. The operator who clicked is the one who needs the answer, and a ten-second window
	 * does not need to survive a reload.
	 */
	stopAsked: ReadonlySet<string>;
	onCancel: (task: IUpdateTask) => void;
	cancelAllFailed?: boolean;
}

const ActivitySection = ({
	tasks,
	stopAsked,
	onCancel,
	cancelAllFailed = false,
}: Readonly<ActivitySectionProps>) => {
	const subjectOf = useSubjectOf();

	if (tasks.length === 0) {
		return (
			<Typography variant="body2" color="text.secondary">
				Nothing is being refreshed right now.
			</Typography>
		);
	}

	const rows = tasks.map((task) => {
		const activity = activityOf(task, stopAsked.has(taskKey(task)));

		return (
			<Box
				key={taskKey(task)}
				data-task-row=""
				tabIndex={-1}
				sx={{ display: "flex", alignItems: "center", gap: 1, py: 0.5 }}
			>
				<RowProgress activity={activity} />

				<Typography
					data-testid={`task-manager-row-${task.updateType}-${task.id}`}
					variant="body2"
					sx={{ flexGrow: 1 }}
				>
					{WORK_VERBS[task.updateType]} {subjectOf(task)} —{" "}
					{describeState(task, activity)}
				</Typography>

				{canBeStopped(task) && (
					<Tooltip title={`Stop refreshing ${task.name}`}>
						{/* A disabled button is not an event target, so the tooltip needs something of its own to
						    hang on while the row is waiting for the instance to agree it stopped. */}
						<span>
							<IconButton
								aria-label={`Stop refreshing ${task.name}`}
								size="small"
								disabled={activity === "stopping"}
								onClick={(event) => {
									// This control is about to stop accepting input, and a disabled element receives
									// no key presses - so leaving focus on it would leave a keyboard reader unable to
									// close the popover it is standing in. Focus moves onto the row instead, which
									// also means the next thing a screen reader announces is the row's new state.
									event.currentTarget
										.closest<HTMLElement>("[data-task-row]")
										?.focus();
									onCancel(task);
								}}
							>
								<CancelIcon fontSize="small" />
							</IconButton>
						</span>
					</Tooltip>
				)}
			</Box>
		);
	});

	return (
		<>
			{cancelAllFailed && (
				<Alert severity="warning" sx={{ py: 0, mb: 0.5 }}>
					{CANCEL_ALL_REFUSED}
				</Alert>
			)}
			{rows}
		</>
	);
};

export default ActivitySection;
