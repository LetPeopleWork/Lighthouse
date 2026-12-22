import type React from "react";
import InputGroup from "../../../components/Common/InputGroup/InputGroup";

const MappingSection: React.FC<{ children: React.ReactNode }> = ({
	children,
}) => (
	<InputGroup title="Connection mapping" initiallyExpanded={true}>
		{children}
	</InputGroup>
);

export default MappingSection;
