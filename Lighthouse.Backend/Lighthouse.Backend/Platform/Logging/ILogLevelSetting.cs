namespace Lighthouse.Backend.Platform.Logging
{
    public interface ILogLevelSetting
    {
        /// <summary>Applies the level at once and keeps it for the next start.</summary>
        void Change(string level);

        /// <summary>Applies the level that was kept.</summary>
        void UseSavedLevel();
    }
}
