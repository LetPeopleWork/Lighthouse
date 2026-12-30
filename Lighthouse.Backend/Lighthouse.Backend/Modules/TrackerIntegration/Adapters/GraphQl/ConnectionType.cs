using GreenDonut;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>
    /// A connection in the schema. It stands on its key, so any module can answer with one, and every module adds the
    /// fields it answers itself.
    /// </summary>
    public class ConnectionType : ObjectType<ConnectionKey>
    {
        // The connection is read once for all its fields, so a field costs nothing against the limit of one request.
        protected override void Configure(IObjectTypeDescriptor<ConnectionKey> descriptor)
        {
            descriptor.Name("Connection").BindFieldsExplicitly();
            descriptor.Field("id").ResolveWith<ConnectionType>(_ => IdOf(default!)).Cost(0);
            descriptor.Field("name").ResolveWith<ConnectionType>(_ => NameOf(default!, default!, default)).Cost(0);
            descriptor.Field("tracker").ResolveWith<ConnectionType>(_ => TrackerOf(default!, default!, default)).Cost(0);
            descriptor.Field("version").ResolveWith<ConnectionType>(_ => VersionOf(default!, default!, default)).Cost(0);
            descriptor.Field("highestPlace").ResolveWith<ConnectionType>(_ => HighestPlaceOf(default!, default!, default)).Cost(0)
                .Description("The highest place, counted from the leaf units, that the tracker can fill. Null when it fills every place.");
            descriptor.Field("signIn").ResolveWith<ConnectionType>(_ => SignInOf(default!, default!, default)).Cost(0);
            descriptor.Field("options").ResolveWith<ConnectionType>(_ => OptionsOf(default!, default!, default)).Cost(0);
        }

        [SafeToCompress]
        public static int IdOf([Parent] ConnectionKey connection) => connection.ConnectionId;

        [SafeToCompress]
        public static Task<string> NameOf([Parent] ConnectionKey connection, ConnectionLoader connections, CancellationToken cancellationToken)
            => Read(connection, connections, listed => listed.Name, cancellationToken);

        [SafeToCompress]
        public static Task<Tracker> TrackerOf([Parent] ConnectionKey connection, ConnectionLoader connections, CancellationToken cancellationToken)
            => Read(connection, connections, listed => listed.Tracker.ToSchema(), cancellationToken);

        [SafeToCompress]
        public static Task<Guid> VersionOf([Parent] ConnectionKey connection, ConnectionLoader connections, CancellationToken cancellationToken)
            => Read(connection, connections, listed => listed.Version, cancellationToken);

        [SafeToCompress]
        public static Task<int?> HighestPlaceOf([Parent] ConnectionKey connection, ConnectionLoader connections, CancellationToken cancellationToken)
            => Read(connection, connections, listed => LevelReach.For(listed.Tracker).HighestPlace, cancellationToken);

        [SafeToCompress]
        public static Task<ConnectionSignIn> SignInOf([Parent] ConnectionKey connection, ConnectionLoader connections, CancellationToken cancellationToken)
            => Read(connection, connections, ConnectionSignIn.Of, cancellationToken);

        // Not marked safe to compress: whoever sets a connection up types these texts, next to what is known about its secrets.
        public static Task<IReadOnlyList<ConnectionOption>> OptionsOf([Parent] ConnectionKey connection, ConnectionLoader connections, CancellationToken cancellationToken)
            => Read<IReadOnlyList<ConnectionOption>>(connection, connections, listed => [.. listed.Options.Select(ConnectionOption.Of)], cancellationToken);

        private static async Task<T> Read<T>(ConnectionKey connection, ConnectionLoader connections, Func<ListedConnection, T> part, CancellationToken cancellationToken)
            => part(await connections.LoadRequiredAsync(connection.ConnectionId, cancellationToken));
    }
}
