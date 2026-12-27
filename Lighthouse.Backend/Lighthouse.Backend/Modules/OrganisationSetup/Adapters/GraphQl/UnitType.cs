using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>A unit in the schema. It holds only its key; every module adds the fields it answers itself.</summary>
    public class UnitType : ObjectType<UnitId>
    {
        private const string OnlyTheKey = "Repeats the key the unit was asked by, which the caller already knows.";

        protected override void Configure(IObjectTypeDescriptor<UnitId> descriptor)
        {
            descriptor.Name("Unit").BindFieldsExplicitly();
            descriptor.Field("level").ResolveWith<UnitType>(_ => LevelOf(default)).Cost(0);
            descriptor.Field("number").ResolveWith<UnitType>(_ => NumberOf(default)).Cost(0);
        }

        [ChecksAccessItself(OnlyTheKey)]
        [SafeToCompress]
        public static int LevelOf([Parent] UnitId unit) => unit.Level.ToNumber();

        [ChecksAccessItself(OnlyTheKey)]
        [SafeToCompress]
        public static int NumberOf([Parent] UnitId unit) => unit.Number;
    }
}
