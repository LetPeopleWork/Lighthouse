import Box from "@mui/material/Box";
import Tab from "@mui/material/Tab";
import Tabs from "@mui/material/Tabs";
import type React from "react";
import { useState } from "react";
import { useSearchParams } from "react-router";
import {
	useConfiguredConnections,
	useForgetConfiguredConnections,
} from "../../../hooks/useConfiguredConnections";
import ConnectionAdditionalFields from "./ConnectionAdditionalFields";
import ConnectionMappingPanel from "./ConnectionMappingPanel";
import CouldNotLoad from "./CouldNotLoad";
import LoneSpinner from "./LoneSpinner";
import MappingSection from "./MappingSection";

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
						<ConnectionAdditionalFields
							key={`fields-${selected.id}`}
							connection={selected}
						/>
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
