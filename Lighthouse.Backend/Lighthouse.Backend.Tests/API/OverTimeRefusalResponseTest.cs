using System.Reflection;
using Lighthouse.Backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// A reader whose over-time request is refused gets an HTTP 400 whose body is the same sentence as before.
    /// </summary>
    public class OverTimeRefusalResponseTest
    {
        private static readonly string[] Causes = ["WindowIsInverted", "HorizonIsNotKept", "MetricTypeIsUnsupported"];

        private const string RefusalTypeName = "Lighthouse.Backend.Modules.FlowMetrics.Application.OverTimeRefusal";

        private const string ResponseTypeName = "Lighthouse.Backend.API.Helpers.OverTimeRefusalResponse";

        [TestCase("WindowIsInverted", "Start date must be before end date.")]
        [TestCase("HorizonIsNotKept", "Horizon must be one of 30, 60 or 90 days.")]
        [TestCase("MetricTypeIsUnsupported", "Unsupported process behavior metric type.")]
        public void AnswerHttp400WithTheSameSentenceAsBefore_WhenARequestIsRefused(string reason, string sentence)
        {
            var response = RefusalResponse.For(reason);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(400), "WHAT: a refused over-time request did not answer HTTP 400. WHY: clients treat 400 as a bad request they can fix. HOW: map every refusal to a bad request.");
                Assert.That(response.Value, Is.EqualTo(sentence), $"WHAT: the 400 body for {reason} changed. WHY: the frontend and clients read this sentence. HOW: keep the text exactly '{sentence}'.");
            }
        }

        [Test]
        public void KnowExactlyThreeCausesOfRefusal()
        {
            var refusalType = typeof(Team).Assembly.GetType(RefusalTypeName);

            if (refusalType is not { IsEnum: true } enumType)
            {
                Assert.Fail($"WHAT: {RefusalTypeName} is not an enum of refusal reasons. WHY: the causes of refusal are a closed set the controllers map one by one. HOW: add the public enum OverTimeRefusal.");
                return;
            }

            Assert.That(Enum.GetNames(enumType), Is.EquivalentTo(Causes),
                "WHAT: the refusal reasons are not exactly WindowIsInverted, HorizonIsNotKept and MetricTypeIsUnsupported. WHY: each reason has its own unchanged 400 sentence. HOW: keep the closed set.");
        }

        private sealed class AnyController : ControllerBase
        {
        }

        private sealed class RefusalResponse
        {
            public int? StatusCode { get; private init; }

            public object? Value { get; private init; }

            public static RefusalResponse For(string reason)
            {
                var refusalType = typeof(Team).Assembly.GetType(RefusalTypeName);
                var responseType = typeof(Team).Assembly.GetTypes().FirstOrDefault(type => type.Name == "OverTimeRefusalResponse" && type.Namespace!.StartsWith("Lighthouse.Backend.API", StringComparison.Ordinal));

                if (refusalType == null)
                {
                    Assert.Fail($"WHAT: {RefusalTypeName} does not exist. WHY: the causes of refusal are a closed set the controllers map one by one. HOW: add the public enum OverTimeRefusal.");
                    return null!;
                }

                if (responseType == null)
                {
                    Assert.Fail("WHAT: OverTimeRefusalResponse does not exist in the API namespace. WHY: one mapping turns an over-time refusal into the unchanged 400 sentence for every controller. HOW: add the static class OverTimeRefusalResponse with RefusedWith(this ControllerBase controller, OverTimeRefusal refusal).");
                    return null!;
                }

                var mapping = responseType.GetMethod("RefusedWith", BindingFlags.Public | BindingFlags.Static, [typeof(ControllerBase), refusalType]);

                if (mapping == null)
                {
                    Assert.Fail("WHAT: OverTimeRefusalResponse has no public static RefusedWith(ControllerBase, OverTimeRefusal). WHY: controllers map a refusal through it. HOW: add that extension method returning the bad request.");
                }

                var result = mapping.Invoke(null, [new AnyController(), Enum.Parse(refusalType, reason)]) as ObjectResult;

                return new RefusalResponse { StatusCode = result?.StatusCode, Value = result?.Value };
            }
        }
    }
}
