using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;

namespace Lighthouse.Backend.Modules.Forecasting.Domain
{
    /// <summary>
    /// Everything about a forecast that is the same in every simulated run, worked out once and then never
    /// written to again: which rows there are, which Team each belongs to, how much work each starts with,
    /// and which rows have to reach zero before another may be worked on.
    ///
    /// It is read-only for the whole forecast, which is what lets ten thousand simulated runs read it at the
    /// same time without a copy each and without anything to race over. What changes during a run lives in
    /// <see cref="TrialState"/>, which belongs to the run that made it.
    ///
    /// Rows are held in the order they were handed in, because that order decides which Feature a Team works
    /// on next and it is the order the product has always used.
    /// </summary>
    public sealed class ForecastRunPlan
    {
        private static readonly int[] NothingToWaitFor = [];

        /// <summary>A row whose work belongs to no Feature at all, which only the ad-hoc forecast has.</summary>
        public const int NoFeature = -1;

        private readonly SimulationResult[] rows;
        private readonly int[] teamOfRow;
        private readonly int[] featureOfRow;
        private readonly Feature[] features;
        private readonly int[] initialRemainingOfRow;
        private readonly int[][] blockersOfRow;
        private readonly int[][] rowsOfTeam;
        private readonly Team[] teams;
        private readonly ForecastSample[] sampleOfTeam;
        private readonly FeatureWip[] featureWipOfTeam;
        private readonly int[] whereTeamDraws;

#pragma warning disable S107 // One immutable plan built once per forecast, from parts computed once each. Grouping them into a record would hide which of them the run reads on its hot path.
        private ForecastRunPlan(
            SimulationResult[] rows,
            int[] teamOfRow,
            int[] featureOfRow,
            Feature[] features,
            int[] initialRemainingOfRow,
            int[][] blockersOfRow,
            int[][] rowsOfTeam,
            Team[] teams,
            ForecastSample[] sampleOfTeam,
            FeatureWip[] featureWipOfTeam)
#pragma warning restore S107
        {
            this.rows = rows;
            this.teamOfRow = teamOfRow;
            this.featureOfRow = featureOfRow;
            this.features = features;
            this.initialRemainingOfRow = initialRemainingOfRow;
            this.blockersOfRow = blockersOfRow;
            this.rowsOfTeam = rowsOfTeam;
            this.teams = teams;
            this.sampleOfTeam = sampleOfTeam;
            this.featureWipOfTeam = featureWipOfTeam;
            whereTeamDraws = [.. teams.Select(WhereATeamDraws)];
        }

        public int RowCount => rows.Length;

        public int TeamCount => teams.Length;

        public int FeatureCount => features.Length;

        /// <summary>
        /// Whether anything in this forecast waits on anything at all. Almost every forecast answers no, and
        /// the run asks whether it is stuck often enough that being able to skip the question matters.
        /// </summary>
        public bool NobodyWaitsForAnything { get; private init; }

        /// <summary>
        /// Only rows whose Team has measured delivery take part. A Team with nothing measured is left out of
        /// the run exactly as it always has been, and its Features fall back to what they reported before.
        /// </summary>
        public static ForecastRunPlan For(
            IReadOnlyList<SimulationResult> allRows,
            IReadOnlyDictionary<int, ForecastSample> sampleByTeam,
            IReadOnlyDictionary<int, FeatureWip> featureWipByTeam,
            ForecastWaits waits)
        {
            var takingPart = allRows.Where(row => row.Team is not null && sampleByTeam.ContainsKey(row.Team.Id)).ToArray();

            var teams = takingPart.Select(row => row.Team).Distinct().ToArray();
            var placeOfTeam = teams
                .Select((team, index) => (team, index))
                .ToDictionary(entry => entry.team, entry => entry.index);

            var teamOfRow = takingPart.Select(row => placeOfTeam[row.Team]).ToArray();

            var features = takingPart.Select(row => row.Feature).Where(feature => feature is not null).Distinct().ToArray();
            var placeOfFeature = features
                .Select((feature, index) => (feature, index))
                .ToDictionary(entry => entry.feature, entry => entry.index);

            return new ForecastRunPlan(
                takingPart,
                teamOfRow,
                takingPart.Select(row => row.Feature is null ? NoFeature : placeOfFeature[row.Feature]).ToArray(),
                features,
                takingPart.Select(row => row.InitialRemainingItems).ToArray(),
                WhatEachRowWaitsFor(takingPart, waits),
                TheRowsOfEachTeam(teamOfRow, teams.Length),
                teams,
                teams.Select(team => sampleByTeam[team.Id]).ToArray(),
                teams.Select(team => TheFeatureWipReadFor(team, featureWipByTeam)).ToArray())
            {
                NobodyWaitsForAnything = waits.NobodyWaitsForAnything,
            };
        }

        /// <summary>
        /// Kept in the order the rows were handed in, because that order decides which Feature a Team works
        /// on next and it is the order the product has always used.
        /// </summary>
        private static int[][] TheRowsOfEachTeam(int[] teamOfRow, int howManyTeams)
        {
            var rowsOfTeam = Enumerable.Range(0, howManyTeams).Select(_ => new List<int>()).ToArray();

            for (var row = 0; row < teamOfRow.Length; row++)
            {
                rowsOfTeam[teamOfRow[row]].Add(row);
            }

            return rowsOfTeam.Select(rows => rows.ToArray()).ToArray();
        }

        public SimulationResult RowAt(int rowIndex) => rows[rowIndex];

        public int TeamOf(int rowIndex) => teamOfRow[rowIndex];

        /// <summary>
        /// Which Feature a row belongs to, as a place in this run rather than as an identifier. Built here
        /// because the run needs to mark a Feature as started once, across every team working it, and an
        /// array indexed by a small number is the only form that costs nothing on the hot path.
        ///
        /// Grouped by the Feature object rather than by its reference id, which is what
        /// <see cref="WhatEachRowWaitsFor"/> uses: waits arrive as ids and have to be looked up by one,
        /// but two Features that have never been imported share an empty id, and folding those together
        /// would have them start on each other's day.
        /// </summary>
        public int FeatureOf(int rowIndex) => featureOfRow[rowIndex];

        public Feature FeatureAt(int featureIndex) => features[featureIndex];

        /// <summary>
        /// Always at least one. A row exists because a Team has work left on a Feature, and "finished" is
        /// decided by a row reaching zero having started above it - a row that started at zero would be
        /// waited on for ever by anything waiting on it.
        /// </summary>
        public int InitialRemainingOf(int rowIndex) => initialRemainingOfRow[rowIndex];

        public int[] MustFinishFirst(int rowIndex) => blockersOfRow[rowIndex];

        public int[] RowsOf(int teamIndex) => rowsOfTeam[teamIndex];

        public Team TeamAt(int teamIndex) => teams[teamIndex];

        /// <summary>
        /// The Team's own place in the random numbers. It comes from the name and not from the database id, because
        /// the id differs between two installations that hold the same Teams, and their forecasts would then differ too.
        /// </summary>
        public int WhereTeamDraws(int teamIndex) => whereTeamDraws[teamIndex];

        // Not string.GetHashCode, which gives another number every time the application starts.
        private static int WhereATeamDraws(Team team)
            => BinaryPrimitives.ReadInt32LittleEndian(SHA256.HashData(Encoding.UTF8.GetBytes(team.Name ?? string.Empty)));

        public ForecastSample SampleOf(int teamIndex) => sampleOfTeam[teamIndex];

        /// <summary>How many Features the Team works on at once, as its leaf capacity in Forecasting holds it.</summary>
        public int FeatureWipOf(int teamIndex) => featureWipOfTeam[teamIndex].Value;

        private static FeatureWip TheFeatureWipReadFor(Team team, IReadOnlyDictionary<int, FeatureWip> featureWipByTeam)
            => featureWipByTeam.TryGetValue(team.Id, out var featureWip)
                ? featureWip
                : throw new InvalidOperationException(
                    $"Team {team.Id} takes part in the forecast, but no Feature WIP was read for it. Read the leaf capacity of every Team the forecast covers (ILeafCapacityStore.ForTeam) and hand its Feature WIP to the plan.");

        /// <summary>
        /// Which rows in the whole run have to reach zero before a row may be worked on. Every row of a
        /// Feature waited on counts, and it is looked up across all the Teams rather than within one of them:
        /// a Feature two Teams share is not finished when the first of them stops.
        ///
        /// A Feature waited on with no row here has already finished, or is not part of this run. Either way
        /// there is nothing to wait for and it holds nobody up.
        /// </summary>
        private static int[][] WhatEachRowWaitsFor(SimulationResult[] rows, ForecastWaits waits)
        {
            if (waits.NobodyWaitsForAnything)
            {
                return rows.Select(_ => NothingToWaitFor).ToArray();
            }

            var rowsOfFeature = Enumerable
                .Range(0, rows.Length)
                .Where(row => rows[row].Feature is not null)
                .GroupBy(row => rows[row].Feature.ReferenceId, StringComparer.Ordinal)
                .ToDictionary(byReferenceId => byReferenceId.Key, byReferenceId => byReferenceId.ToArray(), StringComparer.Ordinal);

            return Enumerable
                .Range(0, rows.Length)
                .Select(row => rows[row].Feature is null
                    ? NothingToWaitFor
                    : waits.Of(rows[row].Feature.ReferenceId)
                        .SelectMany(blocker => rowsOfFeature.GetValueOrDefault(blocker, NothingToWaitFor))
                        .ToArray())
                .ToArray();
        }
    }
}
