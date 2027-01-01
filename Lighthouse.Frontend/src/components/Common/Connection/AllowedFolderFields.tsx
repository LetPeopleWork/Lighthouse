import type React from "react";

interface AllowedFolderFieldsProps {
	/** The full path of the connected folder; empty until one is chosen. */
	path: string;
	onPathChange: (path: string) => void;
}

/** The allowed folder a connection reads from, and the path inside it. */
const AllowedFolderFields: React.FC<AllowedFolderFieldsProps> = () => null;

export default AllowedFolderFields;
