using System.Text.RegularExpressions;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The rules that keep a module's layers where they belong, each defined once so the real code and a made-up
    /// set of types are checked by the same rule. The namespaces a rule is about are parameters, so a test can hand
    /// it made-up types in their place, and the next module can reuse the rule with its own names.
    /// </summary>
    /// <remarks>
    /// The rules read the compiled IL rather than ArchUnitNET's dependency graph, because in a Release build,
    /// which is what CI tests, that graph drops what an async method uses.
    /// </remarks>
    internal static class ModuleRules
    {
        public const string FlowMetricsDomainNamespace = "Lighthouse.Backend.Modules.FlowMetrics.Domain";

        public const string FlowMetricsDomain = @"^Lighthouse\.Backend\.Modules\.FlowMetrics\.Domain(\.|$)";

        public const string TheBaseLibrary = @"^System(\.|$)";

        public const string FlowMetricsModule = @"^Lighthouse\.Backend\.Modules\.FlowMetrics(\.|$)";

        public const string ForecastingModule = @"^Lighthouse\.Backend\.Modules\.Forecasting(\.|$)";

        public const string PromisesModule = @"^Lighthouse\.Backend\.Modules\.Promises(\.|$)";

        public const string AccessModule = @"^Lighthouse\.Backend\.Modules\.Access(\.|$)";

        public const string LicensingModule = @"^Lighthouse\.Backend\.Modules\.Licensing(\.|$)";

        // A property, not a constant: the namespace-move law reads constants and fields for the types they see, and this one
        // deliberately sees none of the types set-up publishes.
        public static string SetUpContracts => $@"^{Regex.Escape(TheSetUpContractsNamespace)}(\.|$)";

        public static string SetUpBehindItsContracts => $@"^(?!{Regex.Escape(TheSetUpContractsNamespace)}(\.|$)){Regex.Escape(TheModulesRoot)}\.OrganisationSetup\.";

        /// <summary>
        /// A forbidden-code pattern that leaves out the Contracts of the given contexts: a context's Contracts are what other
        /// contexts reach it through, so the contracts rule makes that reach legal and a per-context rule only governs the rest.
        /// </summary>
        public static string WithoutTheContractsOf(string forbidden, params string[] contexts)
            => $"^{string.Concat(contexts.Select(context => $"(?!{Regex.Escape(ContextContractsMembership.ContractsOf(context))}(\\.|$))"))}(?:{forbidden})";

        /// <summary>
        /// A forbidden-code pattern that leaves out the whole of the given contexts: the contracts rule owns every edge into another
        /// context's code outside its Contracts, so a per-context rule that reads that context as forbidden would give the edge a second owner.
        /// </summary>
        public static string WithoutTheContextsOf(string forbidden, params string[] contexts)
            => $"^{string.Concat(contexts.Select(context => $"(?!{Regex.Escape(TheModulesRoot)}\\.{Regex.Escape(context)}(\\.|$))"))}(?:{forbidden})";

        private static string TheModulesRoot => ContextContractsMembership.TheModulesRoot;

        private static string TheSetUpContractsNamespace => ContextContractsMembership.ContractsOf("OrganisationSetup");

        public const string FlowMetricsAdapters = @"^Lighthouse\.Backend\.Modules\.FlowMetrics\.Adapters(\.|$)";

        public const string TheCompositionRoot = "Lighthouse.Backend.Program";

        public const string AnyNamespace = "^";

        /// <summary>
        /// The exact full names of the domain event types a context publishes in its Contracts, as a regular-expression
        /// alternation, or null when it publishes none.
        /// </summary>
        public static string? EventsOf(string context)
        {
            var contracts = $"Lighthouse.Backend.Modules.{context}.Contracts";
            var names = typeof(global::Lighthouse.Backend.Models.Feature).Assembly.GetTypes()
                .Where(type => type.Namespace == contracts && typeof(global::Lighthouse.Backend.Models.Events.IDomainEvent).IsAssignableFrom(type))
                .Select(type => Regex.Escape(type.FullName!))
                .Order(StringComparer.Ordinal)
                .ToList();

            return names.Count == 0 ? null : string.Join("|", names);
        }

        /// <summary>
        /// A front-door pattern that leaves out the context's own event types: a context publishing an event lets any
        /// reacting context name it, and the types nested in an event travel with it, so the rule about who may reach the context's
        /// front door is about everything else.
        /// </summary>
        public static string WithoutTheEvents(string frontDoor, string context)
            => Exempting(EventsOf(context) is { } events ? [events] : [], frontDoor);

        /// <summary>
        /// A front-door pattern that leaves out the context's own event types and every other type the context publishes in
        /// its Contracts: what a context publishes is there for others to reach, so the rule about who may reach its front
        /// door is about the types it keeps to itself.
        /// </summary>
        public static string WithoutTheEventsAndThePublishedTypes(string frontDoor, string context)
        {
            var published = ContextContractsMembership.Entries.Concat(ContextContractsMembership.PublishedInPlace)
                .Where(entry => entry.Type.Area == context && !entry.Type.OldNamespace.EndsWith(".Models.Events", StringComparison.Ordinal))
                .Select(entry => Regex.Escape($"{ContextContractsMembership.ContractsOf(context)}.{entry.Type.Name}"))
                .Order(StringComparer.Ordinal);

            return Exempting([.. (EventsOf(context) is { } events ? [events] : Array.Empty<string>()), .. published], frontDoor);
        }

        private static string Exempting(IReadOnlyCollection<string> exemptFullNames, string frontDoor)
            => exemptFullNames.Count == 0 ? frontDoor : $"{EventExemptionPrefix}{string.Join("|", exemptFullNames)})(?:[+/].*)?$)(?:{frontDoor})";

        // A pattern that starts like this exempts whole types by full name, so it is matched against the type's full name;
        // every other pattern is about namespaces.
        private const string EventExemptionPrefix = "^(?!(?:";

        public const string TheWriteBackRound = @"^Lighthouse\.Backend\.Modules\.Forecasting\.Application\.WriteBack(\.|$)";

        private const string MicrosoftExtensions = @"^Microsoft\.Extensions(\.|$)";

        private static readonly TimeSpan PatternTimeout = TimeSpan.FromSeconds(1);

        /// <summary>Whether the type, or the top-level type it is nested in, is a type of the round the pattern names by full name.</summary>
        public static bool IsARoundType(TypeReference type, string roundPattern)
        {
            var topLevel = type;
            while (topLevel.DeclaringType is not null)
            {
                topLevel = topLevel.DeclaringType;
            }

            return type is not GenericParameter && Regex.IsMatch(topLevel.FullName, roundPattern, RegexOptions.None, PatternTimeout);
        }

        /// <summary>
        /// The types outside the module that reach its Domain are exactly the listed ones: a new one fails and is
        /// named, and a listed one that no longer reaches the Domain fails until it is deleted from the list.
        /// </summary>
        public static InboundVerdict DomainIsReachedFromOutsideOnlyBy(ModuleDefinition module, IReadOnlyCollection<string> listed, string moduleNamespaces = FlowMetricsModule, string domain = FlowMetricsDomain, string outside = AnyNamespace, ModuleWording? wording = null)
            => new(
                OutsideDependents(module, domain, outside, moduleNamespaces),
                listed,
                $"Types outside namespaces matching \"{moduleNamespaces}\" should reach types in namespaces matching \"{domain}\" only " +
                $"from the types on the list, because {WordsFor(wording).Of("Domain")} holds the module's own calculations and the module answers the " +
                "rest of the code through its Application. Every outside type that reaches the Domain directly ties that code to " +
                "how the module calculates, so the module can no longer change its calculations on its own. Call the module's " +
                "Application instead; the list only shrinks.");

        /// <summary>
        /// Nothing outside the module reaches its Adapters except the composition root, which registers them. The
        /// composition root is compared both ways too, so a root that stops reaching the Adapters fails as well.
        /// </summary>
        public static InboundVerdict AdaptersAreReachedFromOutsideOnlyByTheCompositionRoot(ModuleDefinition module, string compositionRoot = TheCompositionRoot, string moduleNamespaces = FlowMetricsModule, string adapters = FlowMetricsAdapters, string outside = AnyNamespace, ModuleWording? wording = null)
            => new(
                OutsideDependents(module, adapters, outside, moduleNamespaces),
                [compositionRoot],
                $"Types outside namespaces matching \"{moduleNamespaces}\" should reach types in namespaces matching \"{adapters}\" only " +
                $"from the composition root {compositionRoot}, because {WordsFor(wording).Of("Adapters")} are how the module talks to storage and runs " +
                "in the background: the composition root registers them and everything else reaches the module through its " +
                "Application. An outside type that uses an adapter directly bypasses the module and depends on how it stores " +
                "its data. Depend on the module's Application contract instead.");

        /// <summary>
        /// The outside types that reach the Application are exactly the listed ones, once the module's own types,
        /// the types in the legal callers' namespaces and the composition root, nested types included, are set aside.
        /// </summary>
        public static InboundVerdict ApplicationIsReachedFromOutsideOnlyBy(
            ModuleDefinition module,
            IReadOnlyCollection<string> listed,
            string moduleNamespaces,
            string application,
            string legalCallerNamespaces,
            string compositionRoot,
            string outside,
            ModuleWording? wording = null)
        {
            var words = WordsFor(wording);

            var dependents = OutsideDependents(module, application, outside, moduleNamespaces, legalCallerNamespaces)
                .Where(dependent => !Regex.IsMatch(dependent.TypeName, compositionRoot, RegexOptions.None, PatternTimeout))
                .ToList();

            return new InboundVerdict(
                dependents,
                listed,
                $"Types outside namespaces matching \"{moduleNamespaces}\" should reach types in namespaces matching \"{application}\" only " +
                $"from namespaces matching \"{legalCallerNamespaces}\", from the composition root matching \"{compositionRoot}\", or from " +
                $"the types on the list, because {words.Of("Application")} is the module's front door for {words.LegalCallers}, " +
                "and every other caller ties more code to how the module answers today, so its contract can no longer change on " +
                $"its own. Let the code react to a domain event the module publishes, or ask {words.LegalCallers} for the answer, " +
                "instead of calling the Application directly; the list only shrinks.");
        }

        /// <summary>
        /// The outside types that reach the module's Http adapters are exactly the listed ones, once the module's own
        /// types and the types in the legal callers' namespaces, nested types included, are set aside. A type that only
        /// applies one of the adapters' attributes reaches them too.
        /// </summary>
        public static InboundVerdict HttpAdaptersAreReachedFromOutsideOnlyBy(
            ModuleDefinition module,
            IReadOnlyCollection<string> listed,
            string moduleNamespaces,
            string httpAdapters,
            string legalCallerNamespaces,
            string outside = AnyNamespace,
            ModuleWording? wording = null)
            => new(
                OutsideDependents(module, httpAdapters, outside, moduleNamespaces, legalCallerNamespaces),
                listed,
                $"Types outside namespaces matching \"{moduleNamespaces}\" should reach types in namespaces matching \"{httpAdapters}\" only " +
                $"from namespaces matching \"{legalCallerNamespaces}\" or from the types on the list, because {WordsFor(wording).Of("Http adapters")} " +
                "are the attributes, filters and authentication handlers the API applies and the composition root registers. Any other " +
                "caller ties its code to how requests are authenticated and guarded, so the module can no longer change that on its own. " +
                "Apply the attribute on an API controller, or call the module's Application, instead; the list only shrinks.");

        /// <summary>
        /// Every edge from a type in the Application to a type in the target namespaces, as "Dependent -> Target",
        /// for the verdict to compare with the listed edges both ways.
        /// </summary>
        public static OutboundVerdict OutboundEdges(ModuleDefinition module, string application, string target, IReadOnlyCollection<string> listed, string rule, string? orTypesWithTheseFullNames = null)
            => new(
                IlDependencies.TypesIn(module, application),
                [.. IlDependencies.DependentsIn(module, application, type => IsATypeIn(type, target) || IsNamedLike(type, orTypesWithTheseFullNames))
                    .SelectMany(dependent => dependent.Targets.Select(reached => $"{dependent.TypeName} -> {reached}"))],
                listed,
                rule,
                application);

        /// <summary>
        /// Every edge from a type of one context under the modules root into another context outside that context's Contracts,
        /// and every edge from a type in a Contracts into anything but the kernel, the base library, Microsoft.Extensions and the
        /// Contracts of any context, as "Dependent -> Target", for the verdict to compare with the listed edges both ways. A
        /// context is the namespace part right under the modules root, so two contexts whose names begin alike stay apart.
        /// </summary>
        public static OutboundVerdict ReachesOtherContextsOnlyThroughContracts(ModuleDefinition module, IReadOnlyCollection<string> listed, string modules, string contracts, string kernel, ModuleWording? wording = null)
        {
            var contexts = module.Types
                .Select(type => ContextOf(type.Namespace, modules))
                .OfType<string>()
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var intoAnotherContextOutsideItsContracts = contexts.SelectMany(context => IlDependencies.DependentsIn(
                module,
                $"^{Regex.Escape($"{modules}.{context}")}(\\.|$)",
                type => !IsCompilerMade(type)
                    && ContextOf(IlDependencies.NamespaceOf(type), modules) is { } reached
                    && reached != context
                    && !IsInTheContractsOf(type, reached, modules, contracts)));

            var fromAContractsOutward = contexts.SelectMany(context => IlDependencies.DependentsIn(
                module,
                $"^{Regex.Escape($"{modules}.{context}.{contracts}")}(\\.|$)",
                type => !IsCompilerMade(type) && !MayBeReachedFromAContracts(type, modules, contracts, kernel)));

            var whose = wording?.Of(contracts) ?? $"the {contracts} of the context it reaches";

            return new(
                IlDependencies.TypesIn(module, $"^{Regex.Escape(modules)}\\."),
                [.. intoAnotherContextOutsideItsContracts.Concat(fromAContractsOutward)
                    .SelectMany(dependent => dependent.Targets.Select(reached => $"{dependent.TypeName} -> {reached}"))
                    .Distinct(StringComparer.Ordinal)],
                listed,
                $"A type of one context in namespaces under \"{modules}\" should reach a type of another context only through that context's {contracts}, " +
                $"and a type in a {contracts} should reach only the kernel matching \"{kernel}\", the base library, Microsoft.Extensions and the {contracts} of any context, " +
                "except along the listed edges. Each edge reads source -> target, and the target's namespace names its context and its layer. " +
                $"Why it matters: a context may change its Domain, Application and Adapters without telling anyone; only what it publishes in its {contracts} is promised to the others, " +
                "so a type reached anywhere else ties the caller to how that context works today. " +
                $"How to fix: name the type through {whose}, move the type there if it is a shape the context publishes, or react to an event the context publishes; the list only shrinks.",
                modules);
        }

        private static string? ContextOf(string namespaceName, string modules)
            => namespaceName.StartsWith($"{modules}.", StringComparison.Ordinal) ? namespaceName[(modules.Length + 1)..].Split('.')[0] : null;

        private static bool IsInTheContractsOf(TypeReference type, string context, string modules, string contracts)
        {
            var namespaceName = IlDependencies.NamespaceOf(type);
            var home = $"{modules}.{context}.{contracts}";

            return namespaceName == home || namespaceName.StartsWith($"{home}.", StringComparison.Ordinal);
        }

        private static bool MayBeReachedFromAContracts(TypeReference type, string modules, string contracts, string kernel)
            => IlDependencies.ResidesInNamespaceMatching(type, kernel)
                || IlDependencies.ResidesInNamespaceMatching(type, TheBaseLibrary)
                || IlDependencies.ResidesInNamespaceMatching(type, MicrosoftExtensions)
                || (ContextOf(IlDependencies.NamespaceOf(type), modules) is { } reached && IsInTheContractsOf(type, reached, modules, contracts));

        private static ModuleWording WordsFor(ModuleWording? wording) => wording ?? ModuleWording.FlowMetrics;

        private static List<IlDependent> OutsideDependents(ModuleDefinition module, string target, string outside, params string[] namespacesSetAside)
        {
            var notOutside = namespacesSetAside.SelectMany(namespaces => IlDependencies.TypesIn(module, namespaces)).ToHashSet(StringComparer.Ordinal);

            return IlDependencies.DependentsIn(module, outside, type => IsATypeIn(type, target))
                .Where(dependent => !notOutside.Contains(dependent.TypeName))
                .ToList();
        }

        /// <summary>
        /// Each named type lives in the layer's namespace, and no type of that name is left behind in the namespace
        /// it moved out of. Types are named as strings, so the rule compiles before and after the move.
        /// </summary>
        public static KernelRuleVerdict TypesLiveInTheirLayer(ModuleDefinition module, string layerNamespace, IReadOnlyCollection<string> typeNames, string formerHome = KernelRules.TheServices)
        {
            var expected = typeNames.Select(name => $"{layerNamespace}.{name}").ToList();

            var leftBehind = IlDependencies.TypesIn(module, formerHome)
                .Where(fullName => typeNames.Contains(SimpleNameOf(fullName), StringComparer.Ordinal))
                .Select(fullName => new IlDependent(fullName, [$"{layerNamespace}.{SimpleNameOf(fullName)}"]))
                .ToList();

            return new KernelRuleVerdict(
                expected,
                leftBehind,
                $"Each of these types should live in namespace \"{layerNamespace}\", and none should be left in namespaces matching \"{formerHome}\", because " +
                "a module shows its layers only when every type it owns sits in the layer the design gives it. A type left " +
                "behind, or a second copy of it, keeps callers on the old home and hides which layer the type belongs to. " +
                "Move the file into the module's folder for that layer and change its namespace line, nothing else.",
                "is left behind instead of moving to")
            {
                MissingSubjects = [.. expected.Where(fullName => module.GetType(fullName) is null)],
            };
        }

        /// <summary>
        /// The completion outlook Forecasting publishes, and the rows and reasons it is made of: pure values another context's
        /// Domain may read, named one by one so that nothing else of Forecasting's Contracts comes with them.
        /// </summary>
        public static string ForecastingsPublishedOutlook
            => $"^(?:{string.Join('|', new[] { typeof(CompletionOutlook), typeof(ForecastRow), typeof(NoForecastReason), typeof(ItemOutlook), typeof(OutlookDates) }.Select(type => Regex.Escape(type.FullName!)))})$";

        /// <summary>
        /// No type in the Domain reaches anything but its own Domain, the shared kernel, the base library and, when they
        /// are named, another context's published types. A Domain that holds no type at all fails too, so a rule pointed
        /// at the wrong namespace cannot pass unseen.
        /// </summary>
        public static KernelRuleVerdict DomainReachesOnlyTheKernelAndTheBaseLibrary(ModuleDefinition module, string domain = FlowMetricsDomain, string kernel = KernelRules.TheModels, string? publishedTypes = null)
        {
            var examined = IlDependencies.TypesIn(module, domain);
            var andThePublishedTypes = publishedTypes is null ? "" : $", the published types matching \"{publishedTypes}\"";

            return new KernelRuleVerdict(
                examined,
                IlDependencies.DependentsIn(module, domain, type => !MayBeReachedFromTheDomain(type, domain, kernel, publishedTypes)),
                $"Types in namespaces matching \"{domain}\" should depend only on types in namespaces matching \"{domain}\", " +
                $"\"{kernel}\" or \"{TheBaseLibrary}\"{andThePublishedTypes}, because the Domain is the module's pure calculations: handed values, " +
                "it gives an answer, and nothing else can change that answer. A Domain type that reaches the module's " +
                "Application or Adapters, Services, the data layer, EF Core or Microsoft.Extensions could read a database, a " +
                "setting or a logger while it calculates, and could no longer be tested by handing it values. What it needs " +
                "from there belongs in the Models or in the module's own Contracts, or the caller should hand it in as a value.")
            {
                MissingSubjects = examined.Count == 0 ? [$"The Domain, any type in a namespace matching \"{domain}\","] : [],
            };
        }

        private static bool MayBeReachedFromTheDomain(TypeReference type, string domain, string kernel, string? publishedTypes)
            => IsCompilerMade(type)
                || (publishedTypes is not null && Regex.IsMatch(IlDependencies.NamespaceOf(type) + "." + OutermostOf(type).Name, publishedTypes, RegexOptions.None, TimeSpan.FromSeconds(1)))
                || IlDependencies.ResidesInNamespaceMatching(type, domain)
                || IlDependencies.ResidesInNamespaceMatching(type, kernel)
                || IlDependencies.ResidesInNamespaceMatching(type, TheBaseLibrary);

        // A generic parameter has no namespace, and the compiler's own helper types (the one holding the data of
        // an array written out in code, for instance) sit in no namespace under a name starting with '<', which no
        // hand-written type can have.
        private static bool IsCompilerMade(TypeReference type)
            => type is GenericParameter || (IlDependencies.NamespaceOf(type).Length == 0 && OutermostOf(type).Name.StartsWith('<'));

        // A generic parameter takes the namespace of the type that declares it, so a type built on a generic base would
        // otherwise count its own type parameter as a second type of the base's namespace.
        private static bool IsATypeIn(TypeReference type, string namespacePattern)
            => !IsCompilerMade(type)
                && (namespacePattern.StartsWith(EventExemptionPrefix, StringComparison.Ordinal)
                    ? Regex.IsMatch(IlDependencies.NamespaceOf(type) + "." + OutermostOf(type).Name, namespacePattern, RegexOptions.None, TimeSpan.FromSeconds(1))
                    : IlDependencies.ResidesInNamespaceMatching(type, namespacePattern));

        private static bool IsNamedLike(TypeReference type, string? fullNamePattern)
            => fullNamePattern is not null
                && !IsCompilerMade(type)
                && Regex.IsMatch(type.FullName.Replace('/', '+'), fullNamePattern, RegexOptions.None, TimeSpan.FromSeconds(1));

        private static TypeReference OutermostOf(TypeReference type)
            => type.DeclaringType is null ? type : OutermostOf(type.DeclaringType);

        private static string SimpleNameOf(string fullName) => fullName[(fullName.LastIndexOf('.') + 1)..];
    }

    /// <summary>
    /// The outside types a rule caught reaching a part of a module, each with what it reached, and the list of the
    /// ones allowed to. <see cref="Check"/> compares the two both ways.
    /// </summary>
    internal sealed record InboundVerdict(IReadOnlyList<IlDependent> Dependents, IReadOnlyCollection<string> Listed, string Rule)
    {
        public void Check()
        {
            var reachedByNewcomers = Dependents
                .Where(dependent => !Listed.Contains(dependent.TypeName, StringComparer.Ordinal))
                .Select(dependent => $"{dependent.TypeName} reaches {string.Join(", ", dependent.Targets)}");

            InlineBaseline.AssertMatches(
                Dependents.Select(dependent => dependent.TypeName),
                Listed,
                $"{Rule}{Environment.NewLine}{string.Join(Environment.NewLine, reachedByNewcomers)}");
        }
    }

    /// <summary>
    /// The edges a rule found from an Application into the namespaces it is about, as "Dependent -> Target",
    /// and the list of the allowed ones. <see cref="Check"/> fails when the Application holds no type, and
    /// otherwise compares the two both ways.
    /// </summary>
    internal sealed record OutboundVerdict(IReadOnlyList<string> Examined, IReadOnlyList<string> Edges, IReadOnlyCollection<string> Listed, string Rule, string Application)
    {
        public void Check()
        {
            if (Examined.Count == 0)
            {
                Assert.Fail(
                    $"{Rule}{Environment.NewLine}No type lives in a namespace matching \"{Application}\", so the rule checked nothing. " +
                    "A namespace that was renamed or emptied leaves the rule green while it guards nothing. Point the rule at " +
                    "the namespace where the module's Application lives now.");
            }

            InlineBaseline.AssertMatches(Edges, Listed, Rule);
        }
    }
}
