namespace Lighthouse.Backend.Platform.Logging
{
    public interface ILogLevelStore
    {
        string? Read();

        void Save(string level);
    }
}
