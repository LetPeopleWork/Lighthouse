using System.Reflection;
using System.Security.Claims;
using HotChocolate;
using HotChocolate.Configuration;
using HotChocolate.Resolvers;
using HotChocolate.Types.Descriptors.Configurations;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;

namespace Lighthouse.Backend.Modules.Access.Adapters.GraphQl
{
    /// <summary>
    /// Puts the check of the read right in front of every schema field that asks for it with <see cref="UnitReadAttribute"/>.
    /// The right is checked before anything looks for the unit, so a caller without it cannot find out which units exist.
    /// </summary>
    public class UnitAccessCheck : TypeInterceptor
    {
        private const string LevelArgument = "level";

        private const string NumberArgument = "number";

        public override void OnBeforeCompleteType(ITypeCompletionContext completionContext, TypeSystemConfiguration configuration)
        {
            if (configuration is not ObjectTypeConfiguration type)
            {
                return;
            }

            foreach (var field in type.Fields.Where(AsksForTheReadRight))
            {
                var check = new UnitCheck(RbacGuardRequirement.TeamRead, "You are not allowed to read this unit.", HowToFindTheUnit(type, field));
                field.MiddlewareConfigurations.Insert(0, new FieldMiddlewareConfiguration(next => context => RunIfAllowed(context, check, next)));
            }
        }

        private static bool AsksForTheReadRight(ObjectFieldConfiguration field)
            => (field.ResolverMember ?? field.Member)?.GetCustomAttribute<UnitReadAttribute>() is not null;

        private static Func<IMiddlewareContext, UnitId> HowToFindTheUnit(ObjectTypeConfiguration type, ObjectFieldConfiguration field)
        {
            if (type.RuntimeType == typeof(UnitId))
            {
                return context => context.Parent<UnitId>();
            }

            if (Takes(field, LevelArgument) && Takes(field, NumberArgument))
            {
                return context => new UnitId(LevelId.FromNumber(context.ArgumentValue<int>(LevelArgument)), context.ArgumentValue<int>(NumberArgument));
            }

            throw new SchemaException(SchemaErrorBuilder.New()
                .SetMessage($"The field {type.Name}.{field.Name} asks for the read right on a unit, but nothing says which unit. Put it on the type Unit, or give it the arguments {LevelArgument} and {NumberArgument}.")
                .Build());
        }

        private static bool Takes(ObjectFieldConfiguration field, string argument) => field.Arguments.Any(taken => taken.Name == argument);

        private static async ValueTask RunIfAllowed(IMiddlewareContext context, UnitCheck check, FieldDelegate next)
        {
            var unit = check.UnitOf(context);
            if (RightOnLevel.For(unit.Level, check.LeafUnitRight) is not { } right)
            {
                Refuse(context, "No such unit.", UnitRefusalCodes.NotFound);
                return;
            }

            var caller = context.GetUser() ?? new ClaimsPrincipal(new ClaimsIdentity());
            var access = context.Services.GetRequiredService<IRbacAdministrationService>();
            if (!await access.CanSatisfyRequirementAsync(caller, right, unit.Number, context.RequestAborted))
            {
                Refuse(context, check.Refusal, UnitRefusalCodes.NotAllowed);
                return;
            }

            await next(context);
        }

        private static void Refuse(IMiddlewareContext context, string message, string code)
            => context.ReportError(ErrorBuilder.New().SetMessage(message).SetCode(code).SetPath(context.Path).Build());

        private sealed record UnitCheck(RbacGuardRequirement LeafUnitRight, string Refusal, Func<IMiddlewareContext, UnitId> UnitOf);
    }
}
