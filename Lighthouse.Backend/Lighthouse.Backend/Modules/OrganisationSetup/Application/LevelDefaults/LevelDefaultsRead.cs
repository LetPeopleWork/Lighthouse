using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    public abstract record LevelDefaultsRead
    {
        private LevelDefaultsRead()
        {
        }

        /// <param name="Levels">Leaf level first, one entry per level the organisation holds.</param>
        public sealed record Found(int ConnectionId, WorkTrackingSystems Tracker, IReadOnlyList<LevelDefaultsOnLevel> Levels) : LevelDefaultsRead;

        public sealed record ConnectionNotFound(int ConnectionId) : LevelDefaultsRead;
    }
}
