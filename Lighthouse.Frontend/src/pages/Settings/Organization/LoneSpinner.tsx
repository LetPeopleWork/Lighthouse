import type React from "react";
import { WidgetBody } from "../../Common/MetricsView/WidgetShell";

const LoneSpinner: React.FC = () => (
	<WidgetBody
		widgetKey="connection-mapping"
		status="loading"
		hasContentToDim={false}
	>
		{null}
	</WidgetBody>
);

export default LoneSpinner;
