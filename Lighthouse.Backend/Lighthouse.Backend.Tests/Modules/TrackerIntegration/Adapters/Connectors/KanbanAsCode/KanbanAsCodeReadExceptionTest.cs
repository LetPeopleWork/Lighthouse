using System.Reflection;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    [TestFixture]
    public class KanbanAsCodeReadExceptionTest
    {
        [Test]
        public void EveryRefusal_AnswersWithACodeThatSaysItIsOne()
        {
            var refusals = typeof(KanbanAsCodeReadException)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(method => method.ReturnType == typeof(KanbanAsCodeReadException))
                .Select(method => (method.Name, ((KanbanAsCodeReadException)method.Invoke(null, [.. method.GetParameters().Select(AnyValueFor)])!).Verdict.Code))
                .ToList();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(refusals, Is.Not.Empty);
            Assert.That(refusals.Where(refusal => refusal.Code is "" or "valid").Select(refusal => refusal.Name), Is.Empty);
        }

        [Test]
        public void ARepositoryThatIsTooLarge_IsToldWithTheLimitAndAWayOut()
        {
            Assert.That(KanbanAsCodeReadException.TooLarge(CardRepositoryReadSettings.Default.MostBytes).Message, Is.EqualTo(
                "Reading the repository needs more than 200 MB, so Lighthouse stopped. If the cards share the repository with other files, keep them on a branch of their own and name that branch in the connection."));
        }

        private static object AnyValueFor(ParameterInfo parameter)
            => parameter.ParameterType == typeof(string) ? "anything" : Activator.CreateInstance(parameter.ParameterType)!;
    }
}
