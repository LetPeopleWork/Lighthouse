using Reading = Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    public enum Determination
    {
        AllWindowsAlike,
        SomeWindowsSound,
        NoWindowSound,
        NotEnoughEvidence,
    }

    public enum CurrentSettingStanding
    {
        Inside,
        Outside,
        NotDetermined,
        NotTested,
    }

    public enum NotTestedReason
    {
        UsesFixedDates,
        NotAPositiveLength,
    }

    public enum SufficiencyReason
    {
        Sufficient,
        TooFewActiveDays,
        DegenerateForecast,
    }

    public enum CellOutcome
    {
        OverForecast,
        WithinBand,
        UnderForecast,
    }

    public enum LevelReading
    {
        SometimesHeld,
        NeverHeld,
        AlwaysHeld,
        NotEvaluated,
    }

#pragma warning disable CS8524 // Every named word has an arm, so a new one stops the build; an int cast outside the enum is no word.
    internal static class RealityCheckReadings
    {
        public static Determination Of(Reading.Determination reading) => reading switch
        {
            Reading.Determination.AllWindowsAlike => Determination.AllWindowsAlike,
            Reading.Determination.SomeWindowsSound => Determination.SomeWindowsSound,
            Reading.Determination.NoWindowSound => Determination.NoWindowSound,
            Reading.Determination.NotEnoughEvidence => Determination.NotEnoughEvidence,
        };

        public static CurrentSettingStanding Of(Reading.CurrentSettingStanding reading) => reading switch
        {
            Reading.CurrentSettingStanding.Inside => CurrentSettingStanding.Inside,
            Reading.CurrentSettingStanding.Outside => CurrentSettingStanding.Outside,
            Reading.CurrentSettingStanding.NotDetermined => CurrentSettingStanding.NotDetermined,
            Reading.CurrentSettingStanding.NotTested => CurrentSettingStanding.NotTested,
        };

        public static NotTestedReason Of(Reading.NotTestedReason reading) => reading switch
        {
            Reading.NotTestedReason.UsesFixedDates => NotTestedReason.UsesFixedDates,
            Reading.NotTestedReason.NotAPositiveLength => NotTestedReason.NotAPositiveLength,
        };

        public static SufficiencyReason Of(Reading.SufficiencyReason reading) => reading switch
        {
            Reading.SufficiencyReason.Sufficient => SufficiencyReason.Sufficient,
            Reading.SufficiencyReason.TooFewActiveDays => SufficiencyReason.TooFewActiveDays,
            Reading.SufficiencyReason.DegenerateForecast => SufficiencyReason.DegenerateForecast,
        };

        public static CellOutcome Of(Reading.CellOutcome reading) => reading switch
        {
            Reading.CellOutcome.OverForecast => CellOutcome.OverForecast,
            Reading.CellOutcome.WithinBand => CellOutcome.WithinBand,
            Reading.CellOutcome.UnderForecast => CellOutcome.UnderForecast,
        };

        public static LevelReading Of(Reading.LevelReading reading) => reading switch
        {
            Reading.LevelReading.SometimesHeld => LevelReading.SometimesHeld,
            Reading.LevelReading.NeverHeld => LevelReading.NeverHeld,
            Reading.LevelReading.AlwaysHeld => LevelReading.AlwaysHeld,
            Reading.LevelReading.NotEvaluated => LevelReading.NotEvaluated,
        };
    }
#pragma warning restore CS8524
}
