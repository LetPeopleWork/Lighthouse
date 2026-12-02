import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Tab from "@mui/material/Tab";
import Tabs from "@mui/material/Tabs";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useContext, useState } from "react";
import InputGroup from "../../../components/Common/InputGroup/InputGroup";
import {
	useConfiguredConnections,
	useForgetConfiguredConnections,
} from "../../../hooks/useConfiguredConnections";
import { useConnectionMapping } from "../../../hooks/useConnectionMapping";
import { useLevels } from "../../../hooks/useLevels";
import type { IMappedLevel } from "../../../models/Mapping/ConnectionMapping";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { WidgetBody } from "../../Common/MetricsView/WidgetShell";
import AddItemTypeDialog from "./AddItemTypeDialog";
import ConnectionMappingLevels, {
	type LevelWords,
} from "./ConnectionMappingLevels";
import {
	COULD_NOT_LOAD_THE_MAPPING,
	subTabNameOf,
} from "./connectionMappingWords";
import RemoveItemTypeDialog from "./RemoveItemTypeDialog";

const CouldNotLoad: React.FC<{ onTryAgain: () => void }> = ({ onTryAgain }) => (
	<Box sx={{ display: "flex", alignItems: "center", gap: 1, p: 2 }}>
		<WarningAmberIcon color="warning" fontSize="small" />
		<Typography variant="body2" color="text.secondary">
			{COULD_NOT_LOAD_THE_MAPPING}
		</Typography>
		<Button size="small" onClick={onTryAgain}>
			Try again
		</Button>
	</Box>
);

const LoneSpinner: React.FC = () => (
	<WidgetBody
		widgetKey="connection-mapping"
		status="loading"
		hasContentToDim={false}
	>
		{null}
	</WidgetBody>
);

/** The words of each level as the organisation named them; the stored key stands in until the levels are read. */
const useLevelWords = (): ((level: string) => LevelWords) => {
	const levels = useLevels();
	return (level) => {
		const named = levels.answer?.find((each) => each.level === level);
		return named
			? { unitSingular: named.unitSingular, unitPlural: named.unitPlural }
			: { unitSingular: level, unitPlural: `${level}s` };
	};
};

type Editing =
	| { kind: "adding"; level: IMappedLevel }
	| { kind: "removing"; level: IMappedLevel; type: string };

/** One connection's mapping: its level rows, and the add and remove dialogs a System Admin edits it with. */
const ConnectionMappingPanel: React.FC<{
	connection: IWorkTrackingSystemConnection;
}> = ({ connection }) => {
	const connectionId = connection.id ?? 0;
	const mapping = useConnectionMapping(connectionId);
	const { connectionMappingService } = useContext(ApiServiceContext);
	const wordsOf = useLevelWords();
	const [editing, setEditing] = useState<Editing | undefined>(undefined);

	if (mapping.isFailed) {
		return <CouldNotLoad onTryAgain={mapping.askAgain} />;
	}
	const read = mapping.answer;
	if (read === undefined) {
		return <LoneSpinner />;
	}
	if (!read.usesItemTypes) {
		return (
			<Typography variant="body2" sx={{ p: 2 }}>
				{`${connection.workTrackingSystem} does not use types; nothing to map.`}
			</Typography>
		);
	}

	// Every write, done or refused, reads the mapping again, so the next one is decided on what is stored now.
	const written = async (write: Promise<void>) => {
		try {
			await write;
		} finally {
			mapping.askAgain();
		}
	};
	const stopEditing = () => setEditing(undefined);

	return (
		<Box sx={{ p: 2 }}>
			<ConnectionMappingLevels
				mapping={read}
				wordsOf={wordsOf}
				onAdd={(level) => setEditing({ kind: "adding", level })}
				onRemove={(level, type) =>
					setEditing({ kind: "removing", level, type })
				}
			/>
			{editing?.kind === "adding" && (
				<AddItemTypeDialog
					{...wordsOf(editing.level.level)}
					unitCount={editing.level.unitCount}
					listed={editing.level.types.map((type) => type.name)}
					onAdd={(type) =>
						written(
							connectionMappingService.addType(
								connectionId,
								editing.level.level,
								type,
								read.version,
							),
						)
					}
					onClose={stopEditing}
				/>
			)}
			{editing?.kind === "removing" && (
				<RemoveItemTypeDialog
					{...wordsOf(editing.level.level)}
					connectionId={connectionId}
					level={editing.level.level}
					type={editing.type}
					onRemove={(confirmedUnits) =>
						written(
							connectionMappingService.removeType(
								connectionId,
								editing.level.level,
								editing.type,
								read.version,
								confirmedUnits,
							),
						)
					}
					onClose={stopEditing}
				/>
			)}
		</Box>
	);
};

const MappingSection: React.FC<{ children: React.ReactNode }> = ({
	children,
}) => (
	<InputGroup title="Connection mapping" initiallyExpanded={true}>
		{children}
	</InputGroup>
);

/** Organization, Connection mapping: a sub-tab per connection, each with how its item types map onto the levels. */
const ConnectionMappingTab: React.FC = () => {
	const connections = useConfiguredConnections();
	const forgetConnections = useForgetConfiguredConnections();
	const [selectedId, setSelectedId] = useState<number | undefined>(undefined);

	if (connections.status === "failed" || connections.status === "refused") {
		return (
			<MappingSection>
				<CouldNotLoad onTryAgain={forgetConnections} />
			</MappingSection>
		);
	}
	if (connections.status === "loading") {
		return (
			<MappingSection>
				<LoneSpinner />
			</MappingSection>
		);
	}

	const selected =
		connections.connections.find((each) => each.id === selectedId) ??
		connections.connections[0];
	return (
		<MappingSection>
			<Box sx={{ width: "100%" }}>
				{selected && (
					<>
						<Tabs
							value={selected.id}
							onChange={(_, id: number) => setSelectedId(id)}
							variant="scrollable"
						>
							{connections.connections.map((connection) => (
								<Tab
									key={connection.id}
									value={connection.id}
									label={subTabNameOf(connection)}
								/>
							))}
						</Tabs>
						<ConnectionMappingPanel key={selected.id} connection={selected} />
					</>
				)}
			</Box>
		</MappingSection>
	);
};

export default ConnectionMappingTab;
