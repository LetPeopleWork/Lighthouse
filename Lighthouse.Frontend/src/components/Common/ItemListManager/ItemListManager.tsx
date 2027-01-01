import WorkspacesIcon from "@mui/icons-material/Workspaces";
import {
	Autocomplete,
	Chip,
	CircularProgress,
	Stack,
	TextField,
	Tooltip,
	Typography,
} from "@mui/material";
import Grid from "@mui/material/Grid";
import type React from "react";
import { useRef, useState } from "react";

interface ItemListManagerProps {
	title: string;
	/** What the input asks for, where "New" and the title do not say enough. */
	inputLabel?: string;
	items: string[];
	onAddItem: (item: string) => void;
	onRemoveItem: (item: string) => void;
	onReorderItems?: (newOrder: string[]) => void;
	suggestions?: string[];
	isLoading?: boolean;
	/** Items that stand for a group, each with the tooltip it shows; they cannot be removed here. */
	groupedItems?: ReadonlyMap<string, string>;
	/** Greys out the whole list: chips cannot be removed and nothing can be added. */
	disabled?: boolean;
}

const ItemListManager: React.FC<ItemListManagerProps> = ({
	title,
	inputLabel = `New ${title}`,
	items,
	onAddItem,
	onRemoveItem,
	onReorderItems,
	suggestions = [],
	isLoading = false,
	groupedItems,
	disabled = false,
}) => {
	const [inputValue, setInputValue] = useState<string>("");
	const [highlightedOption, setHighlightedOption] = useState<string | null>(
		null,
	);
	const [draggedIndex, setDraggedIndex] = useState<number | null>(null);
	const inputRef = useRef<HTMLInputElement>(null);

	const filteredSuggestions = suggestions.filter(
		(suggestion) => !items.includes(suggestion),
	);

	const findCaseInsensitiveSuggestion = (value: string): string | null => {
		const normalizedValue = value.trim().toLowerCase();
		const match = filteredSuggestions.find(
			(suggestion) => suggestion.toLowerCase() === normalizedValue,
		);
		return match ?? null;
	};

	const addItem = (value: string) => {
		if (value.trim()) {
			// Check if there's a case-insensitive match with a suggestion
			const suggestionMatch = findCaseInsensitiveSuggestion(value);

			// If there's a match, use the original casing from suggestions
			onAddItem(suggestionMatch ?? value.trim());
			setInputValue("");
			setHighlightedOption(null);
		}
	};

	const handleDragStart = (e: React.DragEvent, index: number) => {
		setDraggedIndex(index);
		e.dataTransfer.effectAllowed = "move";
		e.dataTransfer.setData("text/html", e.currentTarget.outerHTML);
		e.dataTransfer.setData("text/plain", items[index]);
	};

	const handleDragOver = (e: React.DragEvent) => {
		e.preventDefault();
		if (e.dataTransfer) {
			e.dataTransfer.dropEffect = "move";
		}
	};

	const handleDrop = (e: React.DragEvent, dropIndex: number) => {
		e.preventDefault();

		if (draggedIndex === null || !onReorderItems) return;

		if (draggedIndex !== dropIndex) {
			const newItems = [...items];
			const draggedItem = newItems[draggedIndex];

			// Remove the dragged item
			newItems.splice(draggedIndex, 1);
			// Insert it at the new position
			newItems.splice(dropIndex, 0, draggedItem);

			onReorderItems(newItems);
		}

		setDraggedIndex(null);
	};

	const handleDragEnd = () => {
		setDraggedIndex(null);
	};

	return (
		<Grid container spacing={2}>
			<Grid size={{ xs: 12 }}>
				<Stack direction="row" spacing={1} sx={{ flexWrap: "wrap", gap: 1 }}>
					{items
						.map((item, index) => ({ item, index }))
						.filter(({ item }) => item.trim())
						.map(({ item, index }) => {
							const groupTooltip = groupedItems?.get(item);
							const chip = (
								<Chip
									key={item}
									label={item}
									color="primary"
									{...chipLookFor(item, groupTooltip, onRemoveItem)}
									disabled={disabled}
									aria-disabled={disabled || undefined}
									draggable={!!onReorderItems}
									onDragStart={(e) => handleDragStart(e, index)}
									onDragOver={handleDragOver}
									onDrop={(e) => handleDrop(e, index)}
									onDragEnd={handleDragEnd}
									sx={{
										cursor: onReorderItems ? "grab" : "default",
										"&:active": {
											cursor: onReorderItems ? "grabbing" : "default",
										},
										opacity: draggedIndex === index ? 0.5 : 1,
									}}
								/>
							);
							return groupTooltip === undefined ? (
								chip
							) : (
								<Tooltip key={item} title={groupTooltip} describeChild>
									{chip}
								</Tooltip>
							);
						})}
				</Stack>
			</Grid>
			<Grid size={{ xs: 12 }}>
				{suggestions.length > 0 ? (
					<>
						<Autocomplete
							freeSolo
							options={filteredSuggestions}
							inputValue={inputValue}
							value={null}
							onInputChange={(_, newInputValue) => {
								setInputValue(newInputValue);
								// MUI resets its highlight without calling onHighlightChange, so the
								// stored option must not outlive the text it was highlighted for.
								setHighlightedOption(null);
							}}
							onClose={() => {
								// A closed list shows no highlight, so Enter must not add one.
								setHighlightedOption(null);
							}}
							onChange={(_, selectedOption) => {
								// This only fires when an option is selected from the dropdown with mouse
								if (selectedOption && typeof selectedOption === "string") {
									addItem(selectedOption);
								}
							}}
							onHighlightChange={(_, option) => {
								setHighlightedOption(option);
							}}
							disableCloseOnSelect={false}
							blurOnSelect={true}
							renderInput={(params) => (
								<TextField
									{...params}
									label={inputLabel}
									disabled={disabled}
									fullWidth
									margin="normal"
									inputRef={inputRef}
									onKeyDown={(e) => {
										if (e.key === "Enter") {
											e.preventDefault();
											e.stopPropagation();

											// The suggestions can change under an open list, so the
											// highlight counts only while the list still offers it.
											if (
												highlightedOption &&
												filteredSuggestions.includes(highlightedOption)
											) {
												addItem(highlightedOption);
											} else if (inputValue.trim()) {
												// Otherwise use the input value
												addItem(inputValue);
											}
										}
									}}
									slotProps={{
										...params.slotProps,
										input: {
											...params.slotProps.input,
											endAdornment: (
												<>
													{isLoading ? (
														<CircularProgress color="inherit" size={20} />
													) : null}
													{params.slotProps.input.endAdornment}
												</>
											),
										},
									}}
								/>
							)}
						/>
						<Typography variant="caption" color="text.secondary">
							Type to select from existing {title.toLowerCase()} or add a new
							one. Press Enter to add.
						</Typography>
					</>
				) : (
					<>
						<TextField
							label={inputLabel}
							disabled={disabled}
							fullWidth
							margin="normal"
							value={inputValue}
							onChange={(e) => setInputValue(e.target.value)}
							onKeyDown={(e) => {
								if (e.key === "Enter" && inputValue.trim()) {
									e.preventDefault();
									addItem(inputValue);
								}
							}}
							inputRef={inputRef}
							slotProps={{
								input: {
									endAdornment: isLoading ? (
										<CircularProgress color="inherit" size={20} />
									) : null,
								},
							}}
						/>
						<Typography variant="caption" color="text.secondary">
							Type a new {title.toLowerCase()} and press Enter to add.
						</Typography>
					</>
				)}
			</Grid>
		</Grid>
	);
};

// A plain chip can be removed. A mapping chip cannot: it is removed by deleting the mapping, so it has no action
// of its own, and without tabIndex a keyboard user would never reach its tooltip. A plain div may not carry a
// name, so the mapping chip is a group named after the mapping.
function chipLookFor(
	item: string,
	groupTooltip: string | undefined,
	onRemoveItem: (item: string) => void,
) {
	if (groupTooltip === undefined) {
		return { onDelete: () => onRemoveItem(item), variant: "outlined" as const };
	}
	return {
		icon: <WorkspacesIcon data-testid="state-mapping-chip-icon" />,
		"data-testid": "state-mapping-chip",
		variant: "filled" as const,
		tabIndex: 0,
		role: "group",
		"aria-label": item,
	};
}

export default ItemListManager;
