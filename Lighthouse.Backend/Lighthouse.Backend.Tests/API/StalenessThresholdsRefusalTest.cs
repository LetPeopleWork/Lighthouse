using System.Reflection;
using System.Runtime.ExceptionServices;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Staleness;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// A staleness threshold outside 0 to 365 days is refused by the value itself, when it is built,
    /// and the caller of a save still gets the same 400 and the same words as before. A threshold that
    /// is already stored keeps loading and keeps being judged, however far out it is.
    /// Types that are not built yet are reached by name, so a missing one fails an assertion that says what is missing.
    /// </summary>
    [TestFixture]
    public class StalenessThresholdsRefusalTest
    {
        private const string StalenessText = "Staleness threshold must be between 0 and 365 days.";
        private const string BlockedStalenessText = "Blocked staleness threshold must be between 0 and 365 days.";

        private static readonly DateOnly AsOfDay = new(2026, 5, 25);
        private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

        [TestCase(-1, 0, StalenessText)]
        [TestCase(366, 0, StalenessText)]
        [TestCase(0, -1, BlockedStalenessText)]
        [TestCase(0, 366, BlockedStalenessText)]
        [TestCase(366, -1, StalenessText)]
        [TestCase(-1, 366, StalenessText)]
        public void RefuseThresholdsOutsideZeroTo365Days_WithTheWordsOfTheFirstBadField_WhenTheyAreBuilt(int timeInState, int blocked, string expectedWords)
        {
            Thresholds.RequireFactory("Taking");
            var refusal = Assert.Catch(() => Thresholds.Taking(timeInState, blocked));

            var answer = Thresholds.FilterAnswerTo(refusal);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.GetType(), Is.EqualTo(Thresholds.ModelType("InvalidValueException")),
                    "WHAT: a bad threshold was not refused as a single-text refusal. WHY: the caller's 400 depends on it. HOW: Taking throws InvalidValueException.");
                Assert.That(answer?.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That(answer?.Value, Is.EqualTo(expectedWords));
            }
        }

        [TestCase(typeof(Team))]
        [TestCase(typeof(Portfolio))]
        public void StartANewUnitWithNoBlockedStalenessThreshold(Type unitType)
        {
            var unit = (Unit)Activator.CreateInstance(unitType)!;

            Assert.That(unit.BlockedStalenessThresholdDays, Is.Zero);
        }

        [TestCase(0, 365)]
        [TestCase(365, 0)]
        public void TakeThresholdsAtTheEndsOfTheRange_WhenTheyAreBuiltAndHandedToAUnit(int timeInState, int blocked)
        {
            foreach (var unitType in new[] { typeof(Team), typeof(Portfolio) })
            {
                var unit = (Unit)Activator.CreateInstance(unitType)!;

                Thresholds.GiveTo(unit, Thresholds.Taking(timeInState, blocked));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(unit.StalenessThresholdDays, Is.EqualTo(timeInState), $"{unitType.Name} time in state");
                    Assert.That(unit.BlockedStalenessThresholdDays, Is.EqualTo(blocked), $"{unitType.Name} blocked");
                }
            }
        }

        [Test]
        public void KeepAStoredThresholdOutsideTheRange_WhenItIsReadFromARow()
        {
            var unit = new Team();

            Thresholds.GiveTo(unit, Thresholds.Stored(400, -3));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unit.StalenessThresholdDays, Is.EqualTo(400));
                Assert.That(unit.BlockedStalenessThresholdDays, Is.EqualTo(-3));
            }
        }

        [Test]
        public void OfferNoWayToBuildThresholds_ExceptByTakingOrByReadingARow()
        {
            var type = Thresholds.ModelType("StalenessThresholds");
            var ways = type.GetConstructors().Select(c => $"public constructor {c}")
                .Concat(type.GetProperties().Where(p => p.SetMethod is { IsPublic: true }).Select(p => $"public setter or init of {p.Name}"))
                .Concat(type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Where(m => m.ReturnType == type && m.Name is not ("Taking" or "Stored")).Select(m => $"public static method {m.Name}"))
                .Concat(type.GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Where(p => p.PropertyType == type).Select(p => $"public static property {p.Name}"))
                .ToList();

            Assert.That(ways, Is.Empty,
                $"WHAT: StalenessThresholds can be built or changed through: {string.Join("; ", ways)}. WHY: any outside caller could then skip the 0 to 365 rule. HOW: only Taking and Stored build one, and it is immutable.");
        }

        [Test]
        public void AnswerBadRequestWithThePlainText_WhenASingleTextRefusalReachesTheFilter()
        {
            var refusal = Thresholds.NewRefusal("InvalidValueException", "Some value is wrong.");

            var answer = Thresholds.FilterAnswerTo(refusal);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer?.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That(answer?.Value, Is.EqualTo("Some value is wrong."));
            }
        }

        [Test]
        public void AnswerBadRequestWithTheTextsInOrder_WhenARefusalWithSeveralTextsReachesTheFilter()
        {
            var refusal = Thresholds.NewRefusal("InvalidValuesException", new List<string> { "Second comes after first.", "A first text." });

            var answer = Thresholds.FilterAnswerTo(refusal);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer?.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That((answer?.Value as IEnumerable<string>)?.ToList(), Is.EqualTo(new List<string> { "Second comes after first.", "A first text." }));
            }
        }

        [Test]
        public void LeaveAnyOtherFailureUnanswered_WhenItReachesTheRefusalFilter()
        {
            var context = Thresholds.ExceptionContextFor(new InvalidOperationException("unrelated"));

            Thresholds.NewFilter().OnException(context);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.Result, Is.Null);
                Assert.That(context.ExceptionHandled, Is.False);
            }
        }

        [TestCase(typeof(Team))]
        [TestCase(typeof(Portfolio))]
        public void JudgeAStoredItemByItsStoredDays_WhenTheStoredThresholdIsOutsideTheRange(Type unitType)
        {
            var unit = (Unit)Activator.CreateInstance(unitType)!;
            unit.StalenessThresholdDays = 400;
            unit.BlockedStalenessThresholdDays = 400;

            var policy = StalenessPolicy.For(unit);
            var atThreshold = policy.Evaluate(InProgressForDays(400), Zurich, AsOfDay);
            var pastThreshold = policy.Evaluate(InProgressForDays(401), Zurich, AsOfDay);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(atThreshold.IsStale, Is.False, "400 days in state with a stored threshold of 400");
                Assert.That(pastThreshold.IsStale, Is.True, "401 days in state with a stored threshold of 400");
            }
        }

        private static StalenessCandidate InProgressForDays(int days)
        {
            var entered = TimeZoneInfo.ConvertTimeToUtc(AsOfDay.AddDays(-(days - 1)).ToDateTime(new TimeOnly(12, 0)), Zurich);
            return new StalenessCandidate(StateCategories.Doing, "Review", entered, IsBlocked: false, BlockedSince: null);
        }

        // Reaches the types of this change by name, because they do not exist before it.
        private static class Thresholds
        {
            private static readonly Assembly Production = typeof(Team).Assembly;

            public static Type ModelType(string name)
                => Production.GetType($"Lighthouse.Backend.Models.{name}")
                   ?? throw new AssertionException($"WHAT: Lighthouse.Backend.Models.{name} does not exist. WHY: staleness refusals are meant to live in the model. HOW: create it.");

            public static object Taking(int timeInState, int blocked) => Build("Taking", timeInState, blocked);

            public static object Stored(int timeInState, int blocked) => Build("Stored", timeInState, blocked);

            public static void GiveTo(Unit unit, object thresholds)
            {
                var take = typeof(Unit).GetMethod("TakeStaleness", [ModelType("StalenessThresholds")])
                           ?? throw new AssertionException("WHAT: a unit has no TakeStaleness(StalenessThresholds). WHY: the unit must take its thresholds only as the checked value. HOW: add it.");
                take.Invoke(unit, [thresholds]);
            }

            public static Exception NewRefusal(string typeName, object text)
            {
                var constructor = ModelType(typeName).GetConstructors()
                    .FirstOrDefault(c => c.GetParameters().Length == 1 && c.GetParameters()[0].ParameterType.IsInstanceOfType(text))
                    ?? throw new AssertionException($"WHAT: {typeName} has no public constructor taking {text.GetType().Name}. WHY: the refusal must carry its text. HOW: add it.");
                return (Exception)constructor.Invoke([text]);
            }

            public static ObjectResult? FilterAnswerTo(Exception refusal)
            {
                var context = ExceptionContextFor(refusal);
                NewFilter().OnException(context);
                return context.Result as ObjectResult;
            }

            public static IExceptionFilter NewFilter()
            {
                var type = Production.GetType("Lighthouse.Backend.API.Filters.InvalidValueExceptionFilter")
                           ?? throw new AssertionException("WHAT: InvalidValueExceptionFilter does not exist. WHY: a refusal thrown by the model must still reach the caller as a 400. HOW: create it in API/Filters.");
                var constructor = type.GetConstructors().Single();
                var mockOf = typeof(Mock).GetMethods().First(m => m is { Name: "Of", IsGenericMethodDefinition: true } && m.GetParameters().Length == 0);
                var collaborators = constructor.GetParameters().Select(p => mockOf.MakeGenericMethod(p.ParameterType).Invoke(null, null)).ToArray();
                return (IExceptionFilter)constructor.Invoke(collaborators);
            }

            public static ExceptionContext ExceptionContextFor(Exception exception)
            {
                var httpContext = new DefaultHttpContext();
                httpContext.Request.Path = new PathString("/api/latest/teams/1");
                var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
                return new ExceptionContext(actionContext, []) { Exception = exception };
            }

            public static MethodInfo RequireFactory(string factory)
                => ModelType("StalenessThresholds").GetMethod(factory, BindingFlags.Public | BindingFlags.Static, [typeof(int), typeof(int)])
                   ?? throw new AssertionException($"WHAT: StalenessThresholds.{factory}(int, int) does not exist. WHY: it is the only way to build the value. HOW: add it.");

            private static object Build(string factory, int timeInState, int blocked)
            {
                var method = RequireFactory(factory);
                try
                {
                    return method.Invoke(null, [timeInState, blocked])!;
                }
                catch (TargetInvocationException failure)
                {
                    ExceptionDispatchInfo.Capture(failure.InnerException!).Throw();
                    throw;
                }
            }
        }
    }
}
