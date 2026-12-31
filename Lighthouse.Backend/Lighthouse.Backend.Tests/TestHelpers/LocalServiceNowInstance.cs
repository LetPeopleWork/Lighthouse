using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// A ServiceNow instance small enough to run inside a test. It answers the way a real one was seen to answer: it honours
    /// sysparm_offset, caps its pages at two rows whatever sysparm_limit asks for, reports the true total in X-Total-Count, and
    /// gives universal time in `value` and its own local time in `display_value`.
    /// </summary>
    internal sealed class LocalServiceNowInstance : IDisposable
    {
        private const int PageSize = 2;

        private readonly HttpListener listener;
        private readonly CancellationTokenSource shutdown = new();

        private LocalServiceNowInstance(HttpListener listener, string baseAddress)
        {
            this.listener = listener;
            BaseAddress = baseAddress;
        }

        public string BaseAddress { get; }

        public bool IgnoresTheQuery { get; set; }

        public int? MatchesForAQuery { get; set; }

        public (string Label, string Value) StateOfTheFirstRecord { get; set; } = ("Resolved", "6");

        /// <summary>
        /// Whether this instance has an active Field value duration metric on the state field.
        /// Off by default, which is what a read-only account sees.
        /// </summary>
        public bool MeasuresStateSpans { get; set; }

        /// <summary>Every path the connector asked for, so a test can assert what it read.</summary>
        public List<string> Requested { get; } = [];

        public static LocalServiceNowInstance Start()
        {
            var port = AFreePort();
            var baseAddress = $"http://127.0.0.1:{port.ToString(CultureInfo.InvariantCulture)}/";

            var listener = new HttpListener();
            listener.Prefixes.Add(baseAddress);
            listener.Start();

            var instance = new LocalServiceNowInstance(listener, baseAddress);
            _ = Task.Run(instance.Serve);

            return instance;
        }

        /// <summary>A connection to this instance.</summary>
        public WorkTrackingSystemConnection AConnection()
        {
            var connection = new WorkTrackingSystemConnection
            {
                Name = "Acme ServiceNow",
                WorkTrackingSystem = WorkTrackingSystems.ServiceNow,
                AuthenticationMethodKey = AuthenticationMethodKeys.ServiceNowBasic,
            };

            connection.Options.AddRange([
                new WorkTrackingSystemConnectionOption { Key = ServiceNowWorkTrackingOptionNames.InstanceUrl, Value = BaseAddress },
                new WorkTrackingSystemConnectionOption { Key = ServiceNowWorkTrackingOptionNames.Username, Value = "lighthouse.integration" },
                new WorkTrackingSystemConnectionOption { Key = ServiceNowWorkTrackingOptionNames.Password, Value = "the-platform-teams-password", IsSecret = true },
            ]);

            return connection;
        }

        public void Dispose()
        {
            shutdown.Cancel();
            listener.Close();
            shutdown.Dispose();
        }

        private async Task Serve()
        {
            while (!shutdown.IsCancellationRequested)
            {
                HttpListenerContext context;

                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
                {
                    return;
                }

                Answer(context);
            }
        }

        private void Answer(HttpListenerContext context)
        {
            var uri = context.Request.Url ?? new Uri(BaseAddress);
            var query = uri.Query;

            lock (Requested)
            {
                Requested.Add(uri.PathAndQuery);
            }

            // The metric tables are separate reads on a real instance, and a listener that
            // answered them with incident records would let a connector that never distinguished
            // them still look correct.
            if (uri.AbsolutePath.Contains("metric_definition", StringComparison.Ordinal))
            {
                Respond(context, MeasuresStateSpans ? [AStateSpanDefinition()] : []);
                return;
            }

            if (uri.AbsolutePath.Contains("metric_instance", StringComparison.Ordinal))
            {
                Respond(context, MeasuresStateSpans ? SpansOfTheFirstRecord() : []);
                return;
            }

            var isFiltered = NarrowsTheTable(query);

            // The flag decides on its own: an instance that honours the query answers with the
            // rows it selects, one that drops the term answers with the whole table.
            var visible = isFiltered && !IgnoresTheQuery
                ? Records().Take(MatchesForAQuery ?? Records().Count).ToList()
                : Records();

            var offset = NumberFromQuery(query, "sysparm_offset");
            var page = visible.Skip(offset).Take(PageSize).ToList();
            var body = Encoding.UTF8.GetBytes($"{{\"result\":[{string.Join(",", page)}]}}");

            context.Response.StatusCode = (int)HttpStatusCode.OK;
            context.Response.ContentType = "application/json";
            context.Response.Headers.Add("X-Total-Count", visible.Count.ToString(CultureInfo.InvariantCulture));
            context.Response.Headers.Add("Link", LinkHeader(uri, offset, visible.Count));
            context.Response.ContentLength64 = body.Length;
            context.Response.OutputStream.Write(body, 0, body.Length);
            context.Response.OutputStream.Close();
        }

        // Narrowing is decided by the team's own terms. Every ServiceNow read now also carries
        // the class clause, and the widening detector's baseline probe carries that clause
        // alone, so "a query is present" would count the baseline as narrowed and report every
        // team as query_matches_whole_table.
        private static bool NarrowsTheTable(string query)
        {
            var teamsTerms = query.TrimStart('?')
                .Split('&', StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(parameter => parameter.StartsWith("sysparm_query=", StringComparison.Ordinal))
                ?["sysparm_query=".Length..];

            if (string.IsNullOrEmpty(teamsTerms))
            {
                return false;
            }

            return Uri.UnescapeDataString(teamsTerms)
                .Split('^', StringSplitOptions.RemoveEmptyEntries)
                .Any(term => !term.StartsWith("sys_class_name", StringComparison.Ordinal)
                    && !term.StartsWith("ORDERBY", StringComparison.Ordinal));
        }

        // INC0000001 sat in New for four weeks and was picked up on the 29th. That gap is the
        // time in the queue, which is not work.
        private static List<string> SpansOfTheFirstRecord()
        {
            return
            [
                ASpan("INC0000001", "New", "2026-07-01 07:00:00"),
                ASpan("INC0000001", "In Progress", "2026-07-29 09:00:00"),
            ];
        }

        private static void Respond(HttpListenerContext context, List<string> rows)
        {
            var body = Encoding.UTF8.GetBytes($"{{\"result\":[{string.Join(",", rows)}]}}");

            context.Response.StatusCode = (int)HttpStatusCode.OK;
            context.Response.ContentType = "application/json";
            context.Response.Headers.Add("X-Total-Count", rows.Count.ToString(CultureInfo.InvariantCulture));
            context.Response.ContentLength64 = body.Length;
            context.Response.OutputStream.Write(body, 0, body.Length);
            context.Response.OutputStream.Close();
        }

        private static string LinkHeader(Uri uri, int offset, int total)
        {
            var links = new List<string> { $"<{PageAddress(uri, 0)}>;rel=\"first\"" };
            var next = offset + PageSize;

            if (next < total)
            {
                links.Add($"<{PageAddress(uri, next)}>;rel=\"next\"");
            }

            links.Add($"<{PageAddress(uri, Math.Max(0, total - PageSize))}>;rel=\"last\"");

            return string.Join(",", links);
        }

        // The real header echoes every sysparm_* it was asked with and moves only the offset. A
        // listener that dropped the query would let a connector which follows the link read the
        // whole table with nothing noticing.
        private static string PageAddress(Uri uri, int offset)
        {
            var parameters = uri.Query.TrimStart('?')
                .Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Where(pair => !pair.StartsWith("sysparm_offset=", StringComparison.Ordinal))
                .Append($"sysparm_offset={offset.ToString(CultureInfo.InvariantCulture)}");

            return $"{uri.GetLeftPart(UriPartial.Path)}?{string.Join("&", parameters)}";
        }

        private List<string> Records()
        {
            return
            [
                ARecord("INC0000001", StateOfTheFirstRecord.Label, StateOfTheFirstRecord.Value,
                    closedDisplay: "2026-07-29 17:25:29", closedValue: "2026-07-30 00:25:29"),
                ARecord("INC0000002", "Resolved", "6", "2026-07-28 09:00:00", "2026-07-28 16:00:00"),
                ARecord("INC0000003", "In Progress", "2"),
                ARecord("INC0000004", "New", "1"),
                ARecord("INC0000005", "Awaiting Vendor", "18"),
            ];
        }

        private static string ARecord(
            string number, string stateLabel, string stateValue, string closedDisplay = "", string closedValue = "")
        {
            return $$"""
                {
                  "sys_id": { "display_value": "{{SysIdOf(number)}}", "value": "{{SysIdOf(number)}}" },
                  "number": { "display_value": "{{number}}", "value": "{{number}}" },
                  "short_description": { "display_value": "Request {{number}}", "value": "Request {{number}}" },
                  "state": { "display_value": "{{stateLabel}}", "value": "{{stateValue}}" },
                  "sys_created_on": { "display_value": "2026-07-01 00:00:00", "value": "2026-07-01 07:00:00" },
                  "opened_at": { "display_value": "2026-07-01 00:00:00", "value": "2026-07-01 07:00:00" },
                  "closed_at": { "display_value": "{{closedDisplay}}", "value": "{{closedValue}}" }
                }
                """;
        }

        /// <summary>The platform handle a record's history is fetched by. Derived so the fixture
        /// can name the same record in two tables without a lookup table.</summary>
        private static string SysIdOf(string number)
        {
            return $"sys{number.ToLowerInvariant()}";
        }

        // Only a Field value duration definition on the configured table measures
        // how long the record held each state. The instance also carries script-calculation
        // definitions on the very same field, and those are not spans.
        private static string AStateSpanDefinition()
        {
            return """
                {
                  "sys_id": { "display_value": "def-state-duration", "value": "def-state-duration" },
                  "name": { "display_value": "Incident State Duration", "value": "Incident State Duration" },
                  "type": { "display_value": "Field value duration", "value": "field_value_duration" },
                  "field": { "display_value": "incident_state", "value": "incident_state" },
                  "table": { "display_value": "incident", "value": "incident" }
                }
                """;
        }

        // The label is in `value`; `field_value` carries the choice number nothing may map by.
        private static string ASpan(string number, string label, string start)
        {
            return $$"""
                {
                  "id": { "display_value": "Incident: {{number}}", "value": "{{SysIdOf(number)}}" },
                  "definition": { "display_value": "Incident State Duration", "value": "def-state-duration" },
                  "field": { "display_value": "incident_state", "value": "incident_state" },
                  "value": { "display_value": "{{label}}", "value": "{{label}}" },
                  "field_value": { "display_value": "1", "value": "1" },
                  "start": { "display_value": "{{start}}", "value": "{{start}}" },
                  "end": { "display_value": "", "value": "" }
                }
                """;
        }

        private static int NumberFromQuery(string query, string key)
        {
            foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var separator = pair.IndexOf('=', StringComparison.Ordinal);

                if (separator > 0
                    && pair[..separator].Equals(key, StringComparison.Ordinal)
                    && int.TryParse(pair[(separator + 1)..], CultureInfo.InvariantCulture, out var value))
                {
                    return value;
                }
            }

            return 0;
        }

        private static int AFreePort()
        {
            var probe = new TcpListener(System.Net.IPAddress.Loopback, 0);
            probe.Start();
            var port = ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();

            return port;
        }
    }
}
