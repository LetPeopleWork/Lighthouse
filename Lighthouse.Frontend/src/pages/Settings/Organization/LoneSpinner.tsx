import type React from "react";
import { WidgetBody } from "../../Common/MetricsView/WidgetShell";

const LoneSpinner: React.FC<{ widgetKey?: string }> = ({
	widgetKey = "connection-mapping",
}) => (
	<WidgetBody widgetKey={widgetKey} status="loading" hasContentToDim={false}>
		{null}
	</WidgetBody>
);

export default LoneSpinner;
