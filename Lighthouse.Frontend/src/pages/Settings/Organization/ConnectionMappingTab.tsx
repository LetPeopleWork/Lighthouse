import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Tab from "@mui/material/Tab";
import Tabs from "@mui/material/Tabs";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useContext, useState } from "react";
import { useSearchParams } from "react-router";
import AddItemTypeDialog from "../../../components/Common/ConnectionMapping/AddItemTypeDialog";
import { COULD_NOT_LOAD_THE_MAPPING } from "../../../components/Common/ConnectionMapping/connectionMappingWords";
import InputGroup from "../../../components/Common/InputGroup/InputGroup";
import {
	useConfiguredConnections,
	useForgetConfiguredConnections,
} from "../../../hooks/useConfiguredConnections";
import { useConnectionMapping } from "../../../hooks/useConnectionMapping";
import { useLevelWords } from "../../../hooks/useLevelWords";
import type { IMappedLevel } from "../../../models/Mapping/ConnectionMapping";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { WidgetBody } from "../../Common/MetricsView/WidgetShell";
import ConnectionMappingLevels from "./ConnectionMappingLevels";
import CopyMappingDialog from "./CopyMappingDialog";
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

type Editing =
	| { kind: "adding"; level: IMappedLevel }
	| { kind: "removing"; level: IMappedLevel; type: string }
	| { kind: "copying" };

/** One connection's mapping: its level rows, and the add and remove dialogs a System Admin edits it with. */
const ConnectionMappingPanel: React.FC<{
	connection: IWorkTrackingSystemConnection;
	/** The other connections of the same tracker kind, which a mapping can be copied from. */
	sources: IWorkTrackingSystemConnection[];
}> = ({ connection, sources }) => {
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
				onCopy={
					sources.length > 0 ? () => setEditing({ kind: "copying" }) : undefined
				}
				defaults={{
					fields: connection.additionalFieldDefinitions ?? [],
					tracker: connection.workTrackingSystem,
					onSaved: mapping.askAgain,
				}}
			/>
			{editing?.kind === "copying" && (
				<CopyMappingDialog
					open
					target={connection}
					sources={sources}
					onClose={stopEditing}
					onCopied={() => {
						mapping.askAgain();
						stopEditing();
					}}
				/>
			)}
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
	// A link from a connection's page names that connection, so its sub-tab opens first.
	const [searchParams] = useSearchParams();
	const [selectedId, setSelectedId] = useState<number | undefined>(() => {
		const named = Number(searchParams.get("connection"));
		return Number.isInteger(named) && named > 0 ? named : undefined;
	});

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
									label={connection.name}
								/>
							))}
						</Tabs>
						<ConnectionMappingPanel
							key={selected.id}
							connection={selected}
							sources={connections.connections.filter(
								(each) =>
									each.id !== selected.id &&
									each.workTrackingSystem === selected.workTrackingSystem,
							)}
						/>
					</>
				)}
			</Box>
		</MappingSection>
	);
};

export default ConnectionMappingTab;
