using ArchUnitNET.NUnit;
using Lighthouse.Backend.Services.Implementation;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class QuietWriteBackSeamArchUnitTest
    {

        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        private static readonly string[] TheOnlyAsynchronousMember = ["FlushAsync"];

        [Test]
        public void TheClassesThatResolveAWriteBack_DoNotDependOnTheWriteBackService()
        {
            Classes().That().HaveFullName(typeof(WriteBackTriggerService).FullName)
                .Or().HaveFullName(typeof(WriteBackValueCalculator).FullName)
                .Should().NotDependOnAny(Types().That().HaveFullName("Lighthouse.Backend.Modules.Forecasting.Application.WriteBack.IWriteBackService"))
                .Because(
                    "ADR-144 D1: the trigger service is a resolver. It returns a plan and performs no I/O, so " +
                    "'did this write?' is answerable from the signature rather than by reading the body.")
                .Check(Architecture);
        }

        /// <summary>
        /// <c>FlushAsync</c> is the collector's only
        /// impure member; a second asynchronous member would mean staging had grown a side effect.
        /// </summary>
        [Test]
        public void WriteBackCollector_HasFlushAsyncAsItsOnlyAsynchronousMember()
        {
            var asynchronousMembers = typeof(WriteBackCollector)
                .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
                .Where(method => typeof(Task).IsAssignableFrom(method.ReturnType))
                .Select(method => method.Name)
                .ToList();

            Assert.That(asynchronousMembers, Is.EquivalentTo(TheOnlyAsynchronousMember));
        }
    }
}
