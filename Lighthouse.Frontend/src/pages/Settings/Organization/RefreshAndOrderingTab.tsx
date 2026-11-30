import Box from "@mui/material/Box";
import type React from "react";
import InputGroup from "../../../components/Common/InputGroup/InputGroup";
import RefreshSettingUpdater from "../Refresh/RefreshSettingUpdater";
import BehaviourSettingsSection from "../System/BehaviourSettingsSection";

const RefreshAndOrderingTab: React.FC = () => {
	return (
		<Box sx={{ mb: 4 }}>
			<BehaviourSettingsSection
				title="Behaviour Settings"
				settingKey="FeatureOrdering"
			/>
			<InputGroup title="Data Freshness">
				<RefreshSettingUpdater />
			</InputGroup>
		</Box>
	);
};

export default RefreshAndOrderingTab;
