using System.Text.RegularExpressions;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Reads the header of a file, which is YAML between two <c>---</c> lines. It reads the same way as the checker of the
    /// Kanban as Code standard: every value stays text, and a field that is there twice is a mistake. The files come from
    /// outside, so nothing in them chooses a type, and a small file cannot unfold into a huge one.
    /// </summary>
    public static partial class CardHeaderReader
    {
        public const int MostValues = 10_000;

        public const int DeepestNesting = 100;

        public const int LongestText = RepositoryFile.LargestInBytes;

        private const string TheOpeningLine = "---\n";

        private static readonly HashSet<string> TagsOfPlainYaml = new(
            ["str", "int", "float", "bool", "null", "timestamp", "map", "seq"],
            StringComparer.Ordinal);

        public static CardFile Read(RepositoryFile file) => new(file.Path, file switch
        {
            RepositoryFile.WithText withText => HeaderIn(withText.Text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n')),
            RepositoryFile.WithoutText withoutText => new CardHeader.Unreadable(withoutText.Reason),
            _ => new CardHeader.Missing(),
        });

        private static CardHeader HeaderIn(string text)
        {
            if (!text.StartsWith(TheOpeningLine, StringComparison.Ordinal))
            {
                return new CardHeader.Missing();
            }

            var closing = TheClosingLine().Match(text, TheOpeningLine.Length);
            if (!closing.Success)
            {
                return new CardHeader.Missing();
            }

            try
            {
                return new Reading(text[TheOpeningLine.Length..(closing.Index + 1)]).TheOnlyDocument() is HeaderValue.Fields fields
                    ? new CardHeader.Readable(fields, HasTextBelow: !text.AsSpan(closing.Index + closing.Length).IsWhiteSpace())
                    : new CardHeader.Missing();
            }
            catch (YamlException mistake)
            {
                // The library's own words are not passed on: they are written for programmers and may repeat the file.
                var line = mistake.Start.Line + 1;
                return new CardHeader.Unreadable(mistake is HeaderMistakeException ? $"{mistake.Message} in line {line}" : $"the header is not valid YAML, see line {line}");
            }
#pragma warning disable CA1031 // One file with a strange header must not end the read of all the others.
            catch (Exception)
#pragma warning restore CA1031
            {
                // The library does not turn each of its failures into one of YAML, and these come without a line.
                return new CardHeader.Unreadable("the header is not valid YAML");
            }
        }

        [GeneratedRegex(@"\n---(?:\n|\z)", RegexOptions.CultureInvariant)]
        private static partial Regex TheClosingLine();

        private sealed class HeaderMistakeException(Mark at, string reason) : YamlException(at, at, reason);

        private sealed record Anchored(HeaderValue Value, int Values, int Length);

        private sealed class Reading(string header)
        {
            private readonly Parser parser = new(new StringReader(header));

            private readonly Dictionary<AnchorName, Anchored> anchors = [];

            private int valuesSoFar;

            private int lengthSoFar;

            public HeaderValue? TheOnlyDocument()
            {
                parser.Consume<StreamStart>();
                if (parser.TryConsume<StreamEnd>(out _))
                {
                    return null;
                }

                parser.Consume<DocumentStart>();
                var value = Next(depth: 1);
                parser.Consume<DocumentEnd>();
                return parser.TryConsume<StreamEnd>(out _) ? value : throw Mistake("a second document starts");
            }

            private HeaderValue Next(int depth)
            {
                if (depth > DeepestNesting)
                {
                    throw Mistake("the header is nested too deeply");
                }

                if (parser.TryConsume<AnchorAlias>(out var alias))
                {
                    if (!anchors.TryGetValue(alias.Value, out var anchored))
                    {
                        throw new HeaderMistakeException(alias.Start, "a reference to something that is not there");
                    }

                    Count(anchored.Values, anchored.Length);
                    return anchored.Value;
                }

                var (valuesBefore, lengthBefore) = (valuesSoFar, lengthSoFar);
                Count(1, (parser.Current as Scalar)?.Value.Length ?? 0);
                if (parser.Current is NodeEvent node)
                {
                    CheckTheTagOf(node);
                    var value = ValueOf(node, depth);
                    if (!node.Anchor.IsEmpty && !anchors.TryAdd(node.Anchor, new Anchored(value, valuesSoFar - valuesBefore, lengthSoFar - lengthBefore)))
                    {
                        throw new HeaderMistakeException(node.Start, "an anchor is there twice");
                    }

                    return value;
                }

                throw Mistake("a value is missing");
            }

            private HeaderValue ValueOf(NodeEvent node, int depth)
            {
                parser.MoveNext();
                return node switch
                {
                    Scalar scalar => new HeaderValue.Text(scalar.Value),
                    SequenceStart => ItemsAt(depth),
                    _ => FieldsAt(depth),
                };
            }

            private HeaderValue.Items ItemsAt(int depth)
            {
                List<HeaderValue> items = [];
                while (!parser.TryConsume<SequenceEnd>(out _))
                {
                    items.Add(Next(depth + 1));
                }

                return new HeaderValue.Items(items);
            }

            private HeaderValue.Fields FieldsAt(int depth)
            {
                Dictionary<string, HeaderValue> fields = new(StringComparer.Ordinal);
                while (!parser.TryConsume<MappingEnd>(out _))
                {
                    var at = parser.Current?.Start ?? Mark.Empty;
                    if (Next(depth + 1) is not HeaderValue.Text name)
                    {
                        throw new HeaderMistakeException(at, "the name of a field is not a text");
                    }

                    if (!fields.TryAdd(name.Value, Next(depth + 1)))
                    {
                        throw new HeaderMistakeException(at, "a field is there twice");
                    }
                }

                return new HeaderValue.Fields(fields);
            }

            // A reference counts with everything it stands for, because whoever prints the value prints all of it.
            private void Count(int values, int length)
            {
                valuesSoFar += values;
                lengthSoFar += length;
                if (valuesSoFar > MostValues)
                {
                    throw Mistake("the header has too many values");
                }

                if (lengthSoFar > LongestText)
                {
                    throw Mistake("the header is too long");
                }
            }

            private static void CheckTheTagOf(NodeEvent node)
            {
                const string PlainYaml = "tag:yaml.org,2002:";
                if (node.Tag.IsEmpty || node.Tag.IsNonSpecific)
                {
                    return;
                }

                if (!node.Tag.Value.StartsWith(PlainYaml, StringComparison.Ordinal) || !TagsOfPlainYaml.Contains(node.Tag.Value[PlainYaml.Length..]))
                {
                    throw new HeaderMistakeException(node.Start, "a value has a tag of its own");
                }
            }

            private HeaderMistakeException Mistake(string reason) => new(parser.Current?.Start ?? Mark.Empty, reason);
        }
    }
}
