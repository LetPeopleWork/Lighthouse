using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// Fields of one request are read at the same time, and a database context breaks when two lookups use it at once. So no
    /// access service, which holds one, may be asked a second question while it still answers the first.
    /// </summary>
    [TestFixture]
    public class AccessChecksOfOneRequestTest : GraphQlAtThePortTest
    {
        private readonly ConcurrentQueue<int> questionsAtOnce = new();

        [Test]
        public async Task No_access_service_is_asked_two_questions_at_once()
        {
            await GivenAccessRulesAreOn(services => services.AddScoped(provider =>
            {
                var slow = DispatchProxy.Create<IRbacAdministrationService, SlowAccessService>();
                ((SlowAccessService)(object)slow).AnswerWith(ActivatorUtilities.CreateInstance<RbacAdministrationService>(provider), questionsAtOnce);
                return slow;
            }));
            await GivenAUnit(1, 7);
            await GivenAUnit(1, 8);
            questionsAtOnce.Clear();

            var answer = await WhenAsked(Alex, "{ a: unit(level: 1, number: 7) { number } b: unit(level: 1, number: 8) { number } reports { id } reportCreationOptions { today } }");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(JsonNode.Parse(answer)!["errors"], Is.Null, $"WHAT: the request was answered {answer}. WHY: the page may ask all of this at once. HOW: see the error.");
                Assert.That(questionsAtOnce, Has.Count.GreaterThanOrEqualTo(3).And.All.EqualTo(1), "WHAT: one access service was asked while it still answered. WHY: it holds one database context, which fails when used twice at once. HOW: give a field a scope of its own, or let the lookups take turns.");
            }
        }

        private class SlowAccessService : DispatchProxy
        {
            private IRbacAdministrationService real = null!;
            private ConcurrentQueue<int> seen = null!;
            private int running;

            public void AnswerWith(IRbacAdministrationService service, ConcurrentQueue<int> questionsAtOnce)
            {
                real = service;
                seen = questionsAtOnce;
            }

            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
                => targetMethod!.ReturnType == typeof(Task<bool>) ? Slowly<bool>(targetMethod, args)
                    : targetMethod.ReturnType == typeof(Task<IReadOnlyList<int>>) ? Slowly<IReadOnlyList<int>>(targetMethod, args)
                    : targetMethod.Invoke(real, args);

            private async Task<T> Slowly<T>(MethodInfo question, object?[]? args)
            {
                seen.Enqueue(Interlocked.Increment(ref running));
                await Task.Delay(50);
                var answer = await (Task<T>)question.Invoke(real, args)!;
                Interlocked.Decrement(ref running);
                return answer;
            }
        }
    }
}
