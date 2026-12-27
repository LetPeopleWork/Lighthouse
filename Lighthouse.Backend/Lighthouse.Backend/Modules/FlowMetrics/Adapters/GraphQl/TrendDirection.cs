namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>Where a metric went since the period before. None when there is nothing to compare with.</summary>
    public enum TrendDirection
    {
        None,
        Up,
        Down,
        Flat,
    }

    internal static class TrendDirections
    {
        /// <summary>The direction a comparison names in a word.</summary>
        public static TrendDirection Named(string direction) => direction switch
        {
            "none" => TrendDirection.None,
            "up" => TrendDirection.Up,
            "down" => TrendDirection.Down,
            "flat" => TrendDirection.Flat,
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "A comparison goes up, down, flat or none. Add the new word to the schema's directions."),
        };
    }
}
