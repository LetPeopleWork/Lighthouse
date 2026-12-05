using System.Linq.Expressions;
using System.Reflection;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// A condition crosses a repository's public surface as an expression, never as a delegate. A delegate condition
    /// cannot be turned into a database filter, so the lookup reads and tracks the whole table. The rule covers the
    /// repository contract and every type, in the production assembly, that implements it; protected and private
    /// members are not part of it. The rule is also run over made-up members, because the failing direction cannot
    /// be shown on the real code without breaking it.
    /// </summary>
    [TestFixture]
    public class RepositoryConditionsAreExpressionsArchUnitTest
    {
        private static readonly string[] ADelegateLookupOffender = ["IRepositoryWithADelegateLookup`1.FindFirst"];

        [Test]
        public void NoPublicMemberOfARepositoryTakesADelegateCondition()
        {
            var repositoryTypes = typeof(Team).Assembly.GetTypes().Where(IsARepository).ToList();

            var offenders = PublicMembersTakingAFunc(repositoryTypes);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(repositoryTypes, Has.Some.EqualTo(typeof(IRepository<>)), "The scan did not find the repository contract, so it checked nothing. Make the scan recognise IRepository<T> and the types that implement it.");
                Assert.That(
                    offenders,
                    Is.Empty,
                    $"These public repository members take a Func parameter, so the database cannot filter by it and the whole table is read: {string.Join(", ", offenders)}. Take an Expression<Func<T, bool>> instead.");
            }
        }

        [Test]
        public void ARepositoryMemberTakingAFuncIsFound()
        {
            var offenders = PublicMembersTakingAFunc([typeof(IRepositoryWithADelegateLookup<Team>)]);

            Assert.That(offenders, Is.EqualTo(ADelegateLookupOffender));
        }

        [Test]
        public void ARepositoryMemberTakingAnExpressionIsNotFlagged()
        {
            var offenders = PublicMembersTakingAFunc([typeof(IRepositoryWithAnExpressionLookup<Team>)]);

            Assert.That(offenders, Is.Empty);
        }

        private static bool IsARepository(Type type)
            => type == typeof(IRepository<>)
                || type.GetInterfaces().Any(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRepository<>));

        private static List<string> PublicMembersTakingAFunc(IEnumerable<Type> types)
            => [.. types
                .SelectMany(type => PublicMembersOf(type).Where(member => member.Parameters.Any(parameter => MentionsAFunc(parameter.ParameterType))).Select(member => $"{type.Name}.{member.Name}"))
                .Order(StringComparer.Ordinal)];

        private static IEnumerable<(string Name, IEnumerable<ParameterInfo> Parameters)> PublicMembersOf(Type type)
        {
            const BindingFlags declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

            return type.GetMethods(declaredPublic).Select(method => (method.Name, (IEnumerable<ParameterInfo>)method.GetParameters()))
                .Concat(type.GetConstructors(declaredPublic).Select(constructor => (type.Name, (IEnumerable<ParameterInfo>)constructor.GetParameters())));
        }

        private static bool MentionsAFunc(Type parameterType)
        {
            if (parameterType.HasElementType)
            {
                return MentionsAFunc(parameterType.GetElementType()!);
            }

            if (!parameterType.IsGenericType)
            {
                return false;
            }

            var definition = parameterType.GetGenericTypeDefinition();

            if (definition == typeof(Expression<>))
            {
                return false;
            }

            return definition == typeof(Func<,>) || parameterType.GetGenericArguments().Any(MentionsAFunc);
        }

        internal interface IRepositoryWithADelegateLookup<T> : IRepository<T> where T : class
        {
            T? FindFirst(Func<T, bool> condition);
        }

        internal interface IRepositoryWithAnExpressionLookup<T> : IRepository<T> where T : class
        {
            T? FindFirst(Expression<Func<T, bool>> condition);
        }
    }
}
