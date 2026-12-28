type Series = { data?: (number | null)[]; color?: string };

/** Stands in for a bar chart where there is no room to draw: it says its bars and their colours and offers each to click. */
export function SpokenBarChart({
	dataset,
	xAxis,
	series,
	onItemClick,
}: Readonly<{
	dataset?: { label: string; value: number }[];
	xAxis?: { data?: string[] }[];
	series: Series[];
	onItemClick?: (event: unknown, bar: { dataIndex: number }) => void;
}>) {
	const labels = dataset?.map(({ label }) => label) ?? xAxis?.[0]?.data ?? [];
	const heightOf = (index: number) =>
		dataset?.[index].value ??
		series.reduce((sum, { data }) => sum + (data?.[index] ?? 0), 0);
	const colourOf = (index: number) =>
		series.find(({ data }) => data?.[index] != null)?.color;
	return (
		<>
			<p data-testid="bars">
				{labels
					.map((label, index) => `${label}=${+heightOf(index).toFixed(2)}`)
					.join(",")}
			</p>
			<p data-testid="bar-colours">
				{labels.map((label, index) => `${label}=${colourOf(index)}`).join(",")}
			</p>
			{labels.map((label, dataIndex) => (
				<button
					type="button"
					key={label}
					onClick={() => onItemClick?.(null, { dataIndex })}
				>
					{`Open the ${label} bar`}
				</button>
			))}
		</>
	);
}
