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
    /// Puts the check of a right in front of every schema field that asks for one with <see cref="UnitReadAttribute"/>,
    /// <see cref="UnitWriteAttribute"/> or, for a right that belongs to no unit, <see cref="NeedsRightAttribute"/>.
    /// The right is checked before anything is looked for, so a caller without it cannot find out what exists.
    /// A field marked <see cref="ChecksAccessItselfAttribute"/> gets no check; it is only told who asks.
    /// </summary>
    public class UnitAccessCheck : TypeInterceptor
    {
        private const string LevelArgument = "level";

        private const string NumberArgument = "number";

        private const string UnitArgument = "unit";

        public override void OnBeforeCompleteType(ITypeCompletionContext completionContext, TypeSystemConfiguration configuration)
        {
            if (configuration is not ObjectTypeConfiguration type)
            {
                return;
            }

            foreach (var field in type.Fields)
            {
                if (RightOnNoUnitAskedFor(type, field) is { } right)
                {
                    field.MiddlewareConfigurations.Insert(0, new FieldMiddlewareConfiguration(next => context => RunIfHeld(context, right, next)));
                }

                if (CheckAskedFor(type, field) is { } check)
                {
                    field.MiddlewareConfigurations.Insert(0, new FieldMiddlewareConfiguration(next => context => RunIfAllowed(context, check, next)));
                }
                else if ((field.ResolverMember ?? field.Member)?.GetCustomAttribute<ChecksAccessItselfAttribute>() is not null)
                {
                    field.MiddlewareConfigurations.Insert(0, new FieldMiddlewareConfiguration(next => context =>
                    {
                        SayWhoAsks(context);
                        return next(context);
                    }));
                }
            }
        }

        private static RbacGuardRequirement? RightOnNoUnitAskedFor(ObjectTypeConfiguration type, ObjectFieldConfiguration field)
        {
            if ((field.ResolverMember ?? field.Member)?.GetCustomAttribute<NeedsRightAttribute>() is not { Right: var right })
            {
                return null;
            }

            return IsOnAUnit(right)
                ? throw new SchemaException(SchemaErrorBuilder.New()
                    .SetMessage($"The field {type.Name}.{field.Name} asks for the right {right} with NeedsRight, but that right is on a unit and nothing says which unit. Use UnitRead or UnitWrite, or name a right that belongs to no unit.")
                    .Build())
                : right;
        }

#pragma warning disable CS8524 // Every named right has an arm, so a new one stops the build; an int cast outside the enum is no right.
        private static bool IsOnAUnit(RbacGuardRequirement right) => right switch
        {
            RbacGuardRequirement.TeamRead or RbacGuardRequirement.TeamWrite or RbacGuardRequirement.TeamContribute
                or RbacGuardRequirement.PortfolioRead or RbacGuardRequirement.PortfolioWrite => true,
            RbacGuardRequirement.SystemAdmin or RbacGuardRequirement.SystemAdminOrBootstrap or RbacGuardRequirement.AnyScopedAdmin
                or RbacGuardRequirement.CanCreateTeam or RbacGuardRequirement.CanCreatePortfolio or RbacGuardRequirement.CanDeleteUnit => false,
        };
#pragma warning restore CS8524

        // A field that asks for both is held to the stronger one.
        private static UnitCheck? CheckAskedFor(ObjectTypeConfiguration type, ObjectFieldConfiguration field)
        {
            var member = field.ResolverMember ?? field.Member;

            if (member?.GetCustomAttribute<UnitWriteAttribute>() is not null)
            {
                return new UnitCheck(RbacGuardRequirement.TeamWrite, "You are not allowed to change this unit.", HowToFindTheUnit(type, field));
            }

            return member?.GetCustomAttribute<UnitReadAttribute>() is null
                ? null
                : new UnitCheck(RbacGuardRequirement.TeamRead, "You are not allowed to read this unit.", HowToFindTheUnit(type, field));
        }

        private static Func<IMiddlewareContext, UnitId> HowToFindTheUnit(ObjectTypeConfiguration type, ObjectFieldConfiguration field)
        {
            if (type.RuntimeType == typeof(UnitId))
            {
                return context => context.Parent<UnitId>();
            }

            if (field.Arguments.Any(argument => argument.Name == UnitArgument && argument.Parameter?.ParameterType == typeof(UnitKey)))
            {
                return context => context.ArgumentValue<UnitKey>(UnitArgument).ToUnitId();
            }

            if (Takes(field, LevelArgument) && Takes(field, NumberArgument))
            {
                return context => new UnitId(LevelId.FromNumber(context.ArgumentValue<int>(LevelArgument)), context.ArgumentValue<int>(NumberArgument));
            }

            throw new SchemaException(SchemaErrorBuilder.New()
                .SetMessage($"The field {type.Name}.{field.Name} asks for a right on a unit, but nothing says which unit. Put it on the type Unit, or give it the argument {UnitArgument} or the arguments {LevelArgument} and {NumberArgument}.")
                .Build());
        }

        private static bool Takes(ObjectFieldConfiguration field, string argument) => field.Arguments.Any(taken => taken.Name == argument);

        private static async ValueTask RunIfHeld(IMiddlewareContext context, RbacGuardRequirement right, FieldDelegate next)
        {
            if (!await Holds(context, right, null))
            {
                Refuse(context, "You are not allowed to do this.", UnitRefusalCodes.NotAllowed);
                return;
            }

            await next(context);
        }

        private static async ValueTask RunIfAllowed(IMiddlewareContext context, UnitCheck check, FieldDelegate next)
        {
            var unit = check.UnitOf(context);
            if (RightOnLevel.For(unit.Level, check.LeafUnitRight) is not { } right)
            {
                Refuse(context, "No such unit.", UnitRefusalCodes.NotFound);
                return;
            }

            if (!await Holds(context, right, unit.Number))
            {
                Refuse(context, check.Refusal, UnitRefusalCodes.NotAllowed);
                return;
            }

            await next(context);
        }

        private static Task<bool> Holds(IMiddlewareContext context, RbacGuardRequirement right, int? unitNumber)
        {
            var caller = SayWhoAsks(context);
            return context.Services.GetRequiredService<IRbacAdministrationService>()
                .CanSatisfyRequirementAsync(caller, right, unitNumber, context.RequestAborted);
        }

        // Held by the request's own services, so every field of the request finds the same one.
        private static ClaimsPrincipal SayWhoAsks(IMiddlewareContext context)
        {
            var caller = context.GetUser() ?? new ClaimsPrincipal(new ClaimsIdentity());
            context.RequestServices.GetRequiredService<RequestCaller>().Is(caller);
            return caller;
        }

        private static void Refuse(IMiddlewareContext context, string message, string code)
            => context.ReportError(ErrorBuilder.New().SetMessage(message).SetCode(code).SetPath(context.Path).Build());

        private sealed record UnitCheck(RbacGuardRequirement LeafUnitRight, string Refusal, Func<IMiddlewareContext, UnitId> UnitOf);
    }
}
