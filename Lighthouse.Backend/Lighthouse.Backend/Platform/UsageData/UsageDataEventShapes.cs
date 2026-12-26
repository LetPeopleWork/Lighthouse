using System.Collections.Frozen;
using Lighthouse.Backend.Models.UsageData;

namespace Lighthouse.Backend.Platform.UsageData
{
    /// <summary>
    /// What each event is allowed to carry. Two of them are about a page somebody opened and say
    /// which one; one says which kind of work tracking system was connected; one says which setting
    /// was switched and which way; the sizing events say when they happened relative to the
    /// Team's Refinement; one says which verdict a Refinement day showed; three say which type of
    /// report was created, opened or exported as a PDF; one says whether a connection's updates run
    /// now or later after its fields were changed; adding and removing a level say where the level sits; the rest are about something somebody did, which
    /// happens on no particular page, and they carry nothing but their name.
    ///
    /// This is a declaration rather than a rule applied at each call site, because the promise it
    /// keeps is that no address travels with an event that has no page. A rule has to be remembered
    /// every time the list grows; a declaration is the thing that grows.
    ///
    /// It also settles a disagreement the vocabulary could not have had while there was one name for
    /// both kinds of page. Now that the name says which kind it is and the address says so too, they
    /// can contradict each other - and a message read straight would be counted as an opening that
    /// never happened, which is a number quietly wrong rather than a message obviously broken.
    /// </summary>
    public static class UsageDataEventShapes
    {
        /// <summary>
        /// The events that are about a page, and the beginning of the address each one's page has.
        /// Read from what this product publishes about its own pages rather than listed again here,
        /// so there is no second copy to fall behind the first.
        /// </summary>
        private static readonly FrozenDictionary<UsageDataEventName, string> ThePageEachEventIsAbout =
            new Dictionary<UsageDataEventName, string>
            {
                [UsageDataEventName.TeamTabOpened] = "/teams/",
                [UsageDataEventName.PortfolioTabOpened] = "/portfolios/",
            }.ToFrozenDictionary();

        /// <summary>
        /// The one event that says which kind of work tracking system it was, because that is the
        /// whole reason it exists - it answers whether a connector anybody built is being used. One
        /// arriving without it would be counted as a connection of no particular kind, which is
        /// worse than not counting it.
        /// </summary>
        private static readonly FrozenSet<UsageDataEventName> EventsThatSayWhichKindOfSystem =
            FrozenSet.ToFrozenSet([UsageDataEventName.WorkTrackingSystemConnected]);

        /// <summary>
        /// The one event that says a setting was switched. It carries which setting and whether it is
        /// now on or off, and only ever the two together: which setting without the direction says
        /// nothing anybody can count, and a direction without the setting could be any switch at all.
        /// </summary>
        private static readonly FrozenSet<UsageDataEventName> EventsThatSayWhichSettingWasSwitched =
            FrozenSet.ToFrozenSet([UsageDataEventName.OptionalFeatureToggled]);

        /// <summary>
        /// The sizing events, which say when they happened relative to the Team's Refinement and
        /// nothing else. That moment is the whole reason they are counted, so one arriving without it
        /// would be counted wrongly; and no other event has a Refinement to be relative to.
        /// </summary>
        private static readonly FrozenSet<UsageDataEventName> EventsThatSayWhenTheyHappenedInRefinement =
            FrozenSet.ToFrozenSet([UsageDataEventName.TeamSizingVoteCast, UsageDataEventName.TeamSizingReadinessReached]);

        /// <summary>
        /// The one event that says which verdict the Refinement tab showed on a Refinement day. The
        /// verdict is the whole reason it is counted, and no other event has a verdict to report.
        /// </summary>
        private static readonly FrozenSet<UsageDataEventName> EventsThatSayWhichVerdictARefinementDayShowed =
            FrozenSet.ToFrozenSet([UsageDataEventName.TeamRefinementDayVerdictShown]);

        /// <summary>
        /// The three report events, which say which type of report was created, opened or exported as
        /// a PDF and nothing else about it. The type is the whole reason they are counted, and no
        /// other event has a report to say anything about.
        /// </summary>
        private static readonly FrozenSet<UsageDataEventName> EventsThatSayWhichTypeOfReport =
            FrozenSet.ToFrozenSet([UsageDataEventName.ReportCreated, UsageDataEventName.ReportOpened, UsageDataEventName.ReportPdfExportStarted]);

        /// <summary>
        /// The one event that says whether a connection's Teams and Portfolios were updated straight
        /// after its fields were changed or left for later. That answer is the whole reason it is
        /// counted, and no other event asks the question.
        /// </summary>
        private static readonly FrozenSet<UsageDataEventName> EventsThatSayWhenTheUpdatesRun =
            FrozenSet.ToFrozenSet([UsageDataEventName.WorkTrackingSystemFieldsChanged]);

        /// <summary>
        /// The two tab openings, which may say roughly how many Features their page holds. Unlike every
        /// other part this one may be absent even where it belongs: a browser opened before the band
        /// existed does not send it, and its openings still count. No other event has a page of
        /// Features to say anything about.
        /// </summary>
        private static readonly FrozenSet<UsageDataEventName> EventsThatSayHowManyFeaturesTheirPageHolds =
            FrozenSet.ToFrozenSet([UsageDataEventName.TeamTabOpened, UsageDataEventName.PortfolioTabOpened]);

        /// <summary>
        /// Adding and removing a level, which say where the level sits counted from the Teams, as a number, and nothing
        /// else about it. The place is the whole reason they are counted, so one arriving without it is
        /// refused rather than counted on no place, and no other event has a level to place.
        /// </summary>
        private static readonly FrozenSet<UsageDataEventName> EventsThatSayWhereALevelSits =
            FrozenSet.ToFrozenSet([UsageDataEventName.LevelAdded, UsageDataEventName.LevelRemoved]);

        /// <summary>
        /// A report being created, which may say which sections it shows. It still counts without them, because a
        /// browser opened before they existed does not send them.
        /// </summary>
        private static readonly FrozenSet<UsageDataEventName> EventsThatSayWhichSectionsAReportShows =
            FrozenSet.ToFrozenSet([UsageDataEventName.ReportCreated]);

        private const int PlaceRightAboveTheTeams = 2;

        private const int HighestLevelPlace = 100;

        public static bool Fits(UsageDataEventReported reported)
        {
            var name = reported.Name;

            return NamesItsPage(name, reported.Route)
                && IsCarriedExactlyWhenDeclared(EventsThatSayWhichKindOfSystem, name, reported.WorkTrackingSystem)
                && IsCarriedExactlyWhenDeclared(EventsThatSayWhichSettingWasSwitched, name, reported.OptionalFeature)
                && IsCarriedExactlyWhenDeclared(EventsThatSayWhichSettingWasSwitched, name, reported.Enabled)
                && IsCarriedExactlyWhenDeclared(EventsThatSayWhenTheyHappenedInRefinement, name, reported.SizingMoment)
                && IsCarriedExactlyWhenDeclared(EventsThatSayWhichVerdictARefinementDayShowed, name, reported.RefinementVerdict)
                && IsCarriedExactlyWhenDeclared(EventsThatSayWhichTypeOfReport, name, reported.ReportTemplate)
                && IsCarriedExactlyWhenDeclared(EventsThatSayWhenTheUpdatesRun, name, reported.Updates)
                && IsCarriedExactlyWhenDeclared(EventsThatSayWhereALevelSits, name, reported.LevelPlace)
                && (reported.LevelPlace is not { } place || IsAPlaceAboveTheTeams(place))
                && IsCarriedOnlyWhenDeclared(EventsThatSayHowManyFeaturesTheirPageHolds, name, reported.FeaturesHeld)
                && (reported.ReportSections is not { } sections || (EventsThatSayWhichSectionsAReportShows.Contains(name) && NamesSectionsOnceEach(sections)));
        }

        /// <summary>
        /// A report shows at least one section and each only once, so a list that is empty or repeats a word was not
        /// made by our own page. A word off the list arrives here as a number no section has.
        /// </summary>
        private static bool NamesSectionsOnceEach(IReadOnlyList<UsageDataReportSection> sections)
        {
            return sections.Count > 0
                && sections.All(Enum.IsDefined)
                && sections.Distinct().Count() == sections.Count;
        }

        /// <summary>
        /// The Teams are the first place, so a level that can be added or removed sits on 2 or higher. No organization
        /// comes anywhere near the cap; it keeps the place a small number, so a large one, which could pass for an id,
        /// never travels in it.
        /// </summary>
        private static bool IsAPlaceAboveTheTeams(int place)
        {
            return place is >= PlaceRightAboveTheTeams and <= HighestLevelPlace;
        }

        private static bool NamesItsPage(UsageDataEventName name, UsageDataRouteKey? route)
        {
            if (!ThePageEachEventIsAbout.TryGetValue(name, out var whereItsPagesAddressBegins))
            {
                return route is null;
            }

            return route is { } named
                && UsageDataRoutePatterns.All.TryGetValue(named, out var address)
                && address.StartsWith(whereItsPagesAddressBegins, StringComparison.Ordinal);
        }

        /// <summary>
        /// Both ways round, deliberately. An event declared to carry a part and arriving without it is
        /// refused, and so is one carrying a part it has no business carrying - without the second
        /// half the declaration would be advice rather than a boundary. Each part is judged on its
        /// own, so a setting switch arriving with only one of its two parts is refused too.
        /// </summary>
        private static bool IsCarriedExactlyWhenDeclared<TPart>(
            FrozenSet<UsageDataEventName> eventsThatCarryIt, UsageDataEventName name, TPart? part)
            where TPart : struct
        {
            return eventsThatCarryIt.Contains(name) == part.HasValue;
        }

        private static bool IsCarriedOnlyWhenDeclared<TPart>(
            FrozenSet<UsageDataEventName> eventsThatMayCarryIt, UsageDataEventName name, TPart? part)
            where TPart : struct
        {
            return !part.HasValue || eventsThatMayCarryIt.Contains(name);
        }
    }
}
