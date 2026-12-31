import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import {
	Box,
	Checkbox,
	Chip,
	CircularProgress,
	FormControlLabel,
	Stack,
	Typography,
} from "@mui/material";
import type React from "react";
import { useConnectionMapping } from "../../../hooks/useConnectionMapping";
import { useWords } from "../../../hooks/useWords";
import {
	type IMappedType,
	itemTypeSpellingKey,
} from "../../../models/Mapping/ConnectionMapping";
import {
	notMappedSentence,
	typesOnLevel,
	untickedSentence,
} from "../../../models/Mapping/mappedTypes";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { nameOfTracker } from "../../../models/WorkTracking/nameOfTracker";
import type { WorkTrackingSystemType } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { useTerminology } from "../../../services/TerminologyContext";
import InputGroup from "../InputGroup/InputGroup";

interface WorkItemTypesComponentProps {
	workItemTypes: string[];
	onAddWorkItemType: (type: string) => void;
	onRemoveWorkItemType: (type: string) => void;
	/** The level of the unit the form edits: the types offered and the words used are that level's. */
	level: number;
	/** The connection whose mapping offers the types; the field waits while there is none. */
	connectionId?: number;
	/** False for a connector that reads no item types: the field then only says so. */
	usesItemTypes?: boolean;
	trackerKind?: WorkTrackingSystemType;
	/** Ticked types a connection change unticked because the new connection does not map them. */
	droppedTypes?: readonly string[];
	/** Board types Load from board left unticked because the connection does not map them. */
	notMappedTypes?: readonly string[];
}

const TypeLines: React.FC<{
	droppedTypes: readonly string[];
	notMappedTypes: readonly string[];
}> = ({ droppedTypes, notMappedTypes }) => (
	<>
		{droppedTypes.map((type) => (
			<Typography key={`dropped-${type}`} variant="body2" color="warning">
				{untickedSentence(type)}
			</Typography>
		))}
		{notMappedTypes.map((type) => (
			<Typography key={`not-mapped-${type}`} variant="body2" color="warning">
				{notMappedSentence(type)}
			</Typography>
		))}
	</>
);

const ReadOnlyTypes: React.FC<{ workItemTypes: string[] }> = ({
	workItemTypes,
}) => (
	<Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: "wrap" }}>
		{workItemTypes.map((type) => (
			<Chip key={type} label={type} />
		))}
	</Stack>
);

const TypesWhileMappingLoads: React.FC<{
	workItemTypes: string[];
	isFailed: boolean;
}> = ({ workItemTypes, isFailed }) => (
	<Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
		<ReadOnlyTypes workItemTypes={workItemTypes} />
		{isFailed ? (
			<Typography variant="body2" color="error">
				Could not load the types. Your selection is kept.
			</Typography>
		) : (
			<CircularProgress size={16} />
		)}
	</Stack>
);

const MappedTypeChoice: React.FC<{
	type: IMappedType;
	tickedAs: string | undefined;
	onTick: (type: string) => void;
	onUntick: (type: string) => void;
}> = ({ type, tickedAs, onTick, onUntick }) => (
	<Box sx={{ display: "flex", alignItems: "center" }}>
		<FormControlLabel
			label={type.name}
			control={
				<Checkbox
					checked={tickedAs !== undefined}
					onChange={() =>
						tickedAs === undefined ? onTick(type.name) : onUntick(tickedAs)
					}
				/>
			}
		/>
		{type.onBothLevels && (
			<WarningAmberIcon
				color="warning"
				fontSize="small"
				titleAccess={`${type.name} is on two levels`}
				aria-label={`${type.name} is on two levels`}
			/>
		)}
	</Box>
);

const MappedTypesPick: React.FC<{
	offered: IMappedType[];
	workItemTypes: string[];
	unitTerm: string;
	onTick: (type: string) => void;
	onUntick: (type: string) => void;
}> = ({ offered, workItemTypes, unitTerm, onTick, onUntick }) => {
	const tickedSpelling = new Map(
		workItemTypes.map((type) => [itemTypeSpellingKey(type), type]),
	);
	return (
		<>
			<Typography variant="body2" color="text.secondary">
				{`From the ${unitTerm} level on this connection`}
			</Typography>
			<Box sx={{ display: "flex", flexWrap: "wrap", columnGap: 2 }}>
				{offered.map((type) => (
					<MappedTypeChoice
						key={type.name}
						type={type}
						tickedAs={tickedSpelling.get(itemTypeSpellingKey(type.name))}
						onTick={onTick}
						onUntick={onUntick}
					/>
				))}
			</Box>
			{workItemTypes.length === 0 && (
				<Typography variant="body2" color="error">
					Pick at least one type.
				</Typography>
			)}
		</>
	);
};

const WorkItemTypesComponent: React.FC<WorkItemTypesComponentProps> = ({
	workItemTypes,
	onAddWorkItemType,
	onRemoveWorkItemType,
	level,
	connectionId,
	usesItemTypes = true,
	trackerKind,
	droppedTypes = [],
	notMappedTypes = [],
}) => {
	const { getTerm } = useTerminology();
	const workItemTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEM);
	const { unit, rightAboveUnit } = useWords();
	const { unitSingular: unitTerm } = unit(level) ?? rightAboveUnit;
	const mapping = useConnectionMapping(
		usesItemTypes ? connectionId : undefined,
	);
	const title = `${workItemTerm} Types`;

	if (!usesItemTypes) {
		return (
			<InputGroup title={title}>
				<Typography>
					{`Item types are not used by ${trackerKind ? nameOfTracker(trackerKind) : "this connection"}`}
				</Typography>
			</InputGroup>
		);
	}

	return (
		<InputGroup title={title}>
			<Stack spacing={1} sx={{ width: "100%" }}>
				{mapping.answer === undefined ? (
					<TypesWhileMappingLoads
						workItemTypes={workItemTypes}
						isFailed={mapping.isFailed}
					/>
				) : (
					<MappedTypesPick
						offered={typesOnLevel(mapping.answer, level)}
						workItemTypes={workItemTypes}
						unitTerm={unitTerm}
						onTick={onAddWorkItemType}
						onUntick={onRemoveWorkItemType}
					/>
				)}
				<TypeLines
					droppedTypes={droppedTypes}
					notMappedTypes={notMappedTypes}
				/>
			</Stack>
		</InputGroup>
	);
};

export default WorkItemTypesComponent;
